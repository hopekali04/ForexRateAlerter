using ForexRateAlerter.Core.DTOs;
using ForexRateAlerter.Core.Interfaces;
using ForexRateAlerter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForexRateAlerter.Infrastructure.Services;

public class ExchangeRateHistoryService : IExchangeRateHistoryService
{
    private readonly ApplicationDbContext _context;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ILogger<ExchangeRateHistoryService> _logger;
    private const string ExchangeRateApiSource = "ExchangeRateAPI";

    public ExchangeRateHistoryService(
        ApplicationDbContext context,
        IExchangeRateService exchangeRateService,
        ILogger<ExchangeRateHistoryService> logger
    )
    {
        _context = context;
        _exchangeRateService = exchangeRateService;
        _logger = logger;
    }

    public async Task StoreCurrentRatesAsync()
    {
        try
        {
            _logger.LogInformation("Starting hourly exchange rate collection...");

            // Fetch all current rates from external API
            var currentRates = await _exchangeRateService.GetAllRatesAsync();

            if (currentRates == null || !currentRates.Any())
            {
                _logger.LogWarning("No rates returned from external API");
                return;
            }

            var timestamp = DateTime.UtcNow;

            // Store each rate in history table
            foreach (var rate in currentRates)
            {
                _context.ExchangeRateHistory.Add(
                    new Core.Models.ExchangeRateHistory
                    {
                        BaseCurrency = rate.BaseCurrency,
                        TargetCurrency = rate.TargetCurrency,
                        Rate = rate.Rate,
                        CreatedAt = timestamp,
                        Source = ExchangeRateApiSource,
                    }
                );
            }

            var savedCount = await _context.SaveChangesAsync();
            _logger.LogInformation(
                $"Stored {savedCount} exchange rate snapshots at {timestamp:yyyy-MM-dd HH:mm:ss} UTC"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store exchange rate history");
            throw;
        }
    }

    public async Task<IEnumerable<TopMoverDto>> GetTopMoversAsync(string timeframe, int limit = 5)
    {
        try
        {
            // Calculate lookback time
            var lookbackTime = timeframe?.ToLower() switch
            {
                "24h" => DateTime.UtcNow.AddHours(-24),
                "7d" => DateTime.UtcNow.AddDays(-7),
                "30d" => DateTime.UtcNow.AddDays(-30),
                _ => DateTime.UtcNow.AddHours(-24),
            };

            _logger.LogInformation(
                $"Fetching top {limit} movers for timeframe: {timeframe} (since {lookbackTime:yyyy-MM-dd HH:mm:ss} UTC)"
            );

            var latestRates = await _exchangeRateService.GetLatestRatesAsync();
            var windows = await RateWindow.LoadAsync(_context, lookbackTime);

            // A pair and its inverse are the same move, so only the conventionally quoted side is listed.
            return latestRates
                .Where(r =>
                    IsConventionalQuote(r.BaseCurrency, r.TargetCurrency)
                    && windows.ContainsKey((r.BaseCurrency, r.TargetCurrency))
                )
                .Select(r =>
                {
                    var window = windows[(r.BaseCurrency, r.TargetCurrency)];
                    return new TopMoverDto
                    {
                        Pair = $"{r.BaseCurrency}/{r.TargetCurrency}",
                        LatestRate = r.Rate,
                        OldestRate = window.Open,
                        ChangePercent = window.ChangePercent(r.Rate),
                        Direction = r.Rate > window.Open ? "up" : "down",
                    };
                })
                .Where(m => m.ChangePercent != 0)
                .OrderByDescending(m => Math.Abs(m.ChangePercent))
                .Take(limit)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to get top movers for timeframe: {timeframe}");
            throw;
        }
    }

    // Market quoting order: the currency listed first is the base of the pair.
    private static readonly string[] QuoteOrder = { "EUR", "GBP", "AUD", "USD", "CAD", "ZAR", "JPY", "MWK" };

    private static bool IsConventionalQuote(string baseCurrency, string targetCurrency)
    {
        var baseRank = Array.IndexOf(QuoteOrder, baseCurrency);
        var targetRank = Array.IndexOf(QuoteOrder, targetCurrency);

        return baseRank >= 0 && targetRank >= 0
            ? baseRank < targetRank
            : string.CompareOrdinal(baseCurrency, targetCurrency) < 0;
    }

    public async Task<IEnumerable<ExchangeRateDto>> GetHistoricalRatesAsync(
        string baseCurrency,
        string targetCurrency,
        int days = 30
    )
    {
        try
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);

            var history = await _context
                .ExchangeRateHistory.Where(r =>
                    r.BaseCurrency == baseCurrency
                    && r.TargetCurrency == targetCurrency
                    && r.CreatedAt >= fromDate
                )
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return history.Select(h => new ExchangeRateDto
            {
                BaseCurrency = h.BaseCurrency,
                TargetCurrency = h.TargetCurrency,
                Rate = h.Rate,
                Timestamp = h.CreatedAt,
                Source = h.Source,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to get historical rates for {BaseCurrency}/{TargetCurrency}",
                baseCurrency,
                targetCurrency
            );
            throw;
        }
    }
}
