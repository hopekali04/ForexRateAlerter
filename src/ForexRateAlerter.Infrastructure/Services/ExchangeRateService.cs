using System.Text.Json;
using System.Text.RegularExpressions;
using ForexRateAlerter.Core.DTOs;
using ForexRateAlerter.Core.Interfaces;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ForexRateAlerter.Infrastructure.Services
{
    public class ExchangeRateService : IExchangeRateService
    {
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ExchangeRateService> _logger;

        private readonly string[] _supportedCurrencies =
        {
            "USD",
            "EUR",
            "GBP",
            "MWK",
            "ZAR",
            "JPY",
            "CAD",
            "AUD",
        };

        public ExchangeRateService(
            ApplicationDbContext context,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ExchangeRateService> logger
        )
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ExchangeRate?> GetLatestRateAsync(
            string baseCurrency,
            string targetCurrency
        )
        {
            return await _context
                .ExchangeRates.Where(r =>
                    r.BaseCurrency == baseCurrency && r.TargetCurrency == targetCurrency
                )
                .OrderByDescending(r => r.Timestamp)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<ExchangeRate>> GetLatestRatesAsync()
        {
            // Use database-side grouping to fetch only the latest rate for each pair
            var latestRates = await _context
                .ExchangeRates.GroupBy(r => new { r.BaseCurrency, r.TargetCurrency })
                .Select(g => g.OrderByDescending(r => r.Timestamp).First())
                .ToListAsync();

            return latestRates;
        }

        public async Task<IEnumerable<EnrichedExchangeRateDto>> GetEnrichedRatesAsync()
        {
            // ExchangeRates only holds the current rate of each pair, so the stats come from the history.
            var latestRates = await GetLatestRatesAsync();
            var windows = await RateWindow.LoadAsync(_context, DateTime.UtcNow.AddHours(-24));

            return latestRates
                .Select(rate =>
                {
                    var window =
                        windows.GetValueOrDefault((rate.BaseCurrency, rate.TargetCurrency))
                        ?? new RateWindow(rate.Rate, rate.Rate, rate.Rate);

                    return new EnrichedExchangeRateDto
                    {
                        BaseCurrency = rate.BaseCurrency,
                        TargetCurrency = rate.TargetCurrency,
                        Rate = rate.Rate,
                        Timestamp = rate.Timestamp,
                        Source = rate.Source,
                        High24h = Math.Max(window.High, rate.Rate),
                        Low24h = Math.Min(window.Low, rate.Rate),
                        Open24h = window.Open,
                        Change24h = window.ChangePercent(rate.Rate),
                    };
                })
                .ToList();
        }

        public async Task<IEnumerable<ExchangeRate>> GetAllRatesAsync()
        {
            // Returns all latest rates for historical collection
            return await GetLatestRatesAsync();
        }

        public async Task<bool> FetchAndStoreLatestRatesAsync()
        {
            try
            {
                var apiKey = _configuration["ExchangeRateApi:ApiKey"]?.Trim();
                var baseUrl = _configuration["ExchangeRateApi:BaseUrl"]?.Trim();

                // 1. Get existing latest rates to compare against (Change Detection)
                var existingRates = (await GetLatestRatesAsync()).ToDictionary(
                    r => $"{r.BaseCurrency}-{r.TargetCurrency}",
                    r => r.Rate
                );

                bool anyChanges = false;
                int successfulFetches = 0;
                var timestamp = DateTime.UtcNow;

                foreach (var baseCurrency in _supportedCurrencies)
                {
                    var url = $"{baseUrl}/{apiKey}/latest/{baseCurrency}";
                    var response = await _httpClient.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogError(
                            $"Failed to fetch rates for {baseCurrency}: {response.StatusCode}"
                        );
                        continue;
                    }

                    var content = await response.Content.ReadAsStringAsync();
                    var apiResponse = JsonSerializer.Deserialize<ExchangeRateApiResponse>(
                        content,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                    );

                    if (apiResponse?.Result == "success" && apiResponse.ConversionRates != null)
                    {
                        successfulFetches++;
                        _logger.LogInformation(
                            "API Response for {Base}: Result={Result}, Rates Count={Count}, Time Last Update UTC={TimeLastUpdate}",
                            baseCurrency,
                            apiResponse.Result,
                            apiResponse.ConversionRates?.Count ?? 0,
                            apiResponse.TimeLastUpdateUtc ?? "N/A"
                        );

                        var newRates = new List<ExchangeRate>();
                        var historyRecords = new List<ExchangeRateHistory>();

                        foreach (var rate in apiResponse.ConversionRates)
                        {
                            if (_supportedCurrencies.Contains(rate.Key) && rate.Key != baseCurrency)
                            {
                                var key = $"{baseCurrency}-{rate.Key}";
                                var currentRateValue = rate.Value;
                                bool isChanged = true;

                                // Check if rate has changed
                                if (existingRates.TryGetValue(key, out var existingRateVal))
                                {
                                    if (existingRateVal == currentRateValue)
                                    {
                                        isChanged = false;
                                    }
                                }

                                if (isChanged)
                                {
                                    // Upsert to ExchangeRates: update existing or add new
                                    var existingEntity =
                                        await _context.ExchangeRates.FirstOrDefaultAsync(r =>
                                            r.BaseCurrency == baseCurrency
                                            && r.TargetCurrency == rate.Key
                                        );

                                    if (existingEntity != null)
                                    {
                                        // Update existing rate
                                        existingEntity.Rate = currentRateValue;
                                        existingEntity.Source = "ExchangeRate-API";
                                        existingEntity.Timestamp = timestamp;
                                    }
                                    else
                                    {
                                        // Add new rate
                                        newRates.Add(
                                            new ExchangeRate
                                            {
                                                BaseCurrency = baseCurrency,
                                                TargetCurrency = rate.Key,
                                                Rate = currentRateValue,
                                                Source = "ExchangeRate-API",
                                                Timestamp = timestamp,
                                            }
                                        );
                                    }

                                    // Add to ExchangeRateHistory (Historical Analysis)
                                    historyRecords.Add(
                                        new ExchangeRateHistory
                                        {
                                            BaseCurrency = baseCurrency,
                                            TargetCurrency = rate.Key,
                                            Rate = currentRateValue,
                                            CreatedAt = timestamp,
                                            Source = "ExchangeRate-API",
                                        }
                                    );
                                    anyChanges = true;
                                }
                            }
                        }

                        if (newRates.Any())
                        {
                            _context.ExchangeRates.AddRange(newRates);
                        }

                        if (historyRecords.Any())
                        {
                            _context.ExchangeRateHistory.AddRange(historyRecords);
                        }

                        if (anyChanges)
                        {
                            _logger.LogInformation(
                                "Detected rate changes for base {BaseCurrency}",
                                baseCurrency
                            );
                        }
                    }
                }

                if (successfulFetches == 0)
                {
                    _logger.LogError("No exchange rates could be fetched for any base currency");
                    return false;
                }

                if (anyChanges)
                {
                    await _context.SaveChangesAsync();
                    _logger.LogInformation(
                        $"Successfully fetched and stored updated exchange rates at {timestamp}"
                    );
                }
                else
                {
                    _logger.LogInformation("No exchange rate changes detected. DB update skipped.");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching exchange rates");
                return false;
            }
        }

        public async Task<IEnumerable<ExchangeRate>> GetRateHistoryAsync(
            string baseCurrency,
            string targetCurrency,
            int days = 30
        )
        {
            var fromDate = DateTime.UtcNow.AddDays(-days);

            return await _context
                .ExchangeRates.Where(r =>
                    r.BaseCurrency == baseCurrency
                    && r.TargetCurrency == targetCurrency
                    && r.Timestamp >= fromDate
                )
                .OrderByDescending(r => r.Timestamp)
                .ToListAsync();
        }

        public async Task<IEnumerable<OHLCData>> GetOHLCDataAsync(
            string baseCurrency,
            string targetCurrency,
            string timeframe = "1h",
            int limit = 100
        )
        {
            // Parse timeframe (1m, 5m, 15m, 1h, 1D)
            var (interval, intervalType) = ParseTimeframe(timeframe);

            var bucketSize = intervalType switch
            {
                "m" => TimeSpan.FromMinutes(interval),
                "h" => TimeSpan.FromHours(interval),
                _ => TimeSpan.FromDays(interval),
            };
            var fromDate = DateTime.UtcNow - bucketSize * limit;

            // ExchangeRates only holds the current rate of each pair, so candles come from the history.
            var rates = await _context
                .ExchangeRateHistory.Where(r =>
                    r.BaseCurrency == baseCurrency
                    && r.TargetCurrency == targetCurrency
                    && r.CreatedAt >= fromDate
                )
                .OrderBy(r => r.CreatedAt)
                .Select(r => new { r.Rate, r.CreatedAt })
                .ToListAsync();

            var ohlcData = new List<OHLCData>();
            decimal? previousClose = null;

            foreach (
                var bucket in rates.GroupBy(r => new DateTime(
                    r.CreatedAt.Ticks - r.CreatedAt.Ticks % bucketSize.Ticks,
                    DateTimeKind.Utc
                ))
            )
            {
                // Rates are sampled, so a candle opens where the previous one closed.
                var open = previousClose ?? bucket.First().Rate;
                var close = bucket.Last().Rate;

                ohlcData.Add(
                    new OHLCData
                    {
                        Time = bucket.Key,
                        Open = open,
                        High = Math.Max(open, bucket.Max(r => r.Rate)),
                        Low = Math.Min(open, bucket.Min(r => r.Rate)),
                        Close = close,
                        BaseCurrency = baseCurrency,
                        TargetCurrency = targetCurrency,
                    }
                );
                previousClose = close;
            }

            return ohlcData.TakeLast(limit).ToList();
        }

        private (int interval, string type) ParseTimeframe(string timeframe)
        {
            // Parse formats like "1m", "5m", "15m", "1h", "1D", or just "D" (defaults to 1)
            if (string.IsNullOrWhiteSpace(timeframe))
            {
                throw new ArgumentException(
                    "Timeframe cannot be null or empty.",
                    nameof(timeframe)
                );
            }

            // Regex pattern: optional digits followed by required letter(s)
            var match = Regex.Match(timeframe.Trim(), @"^(\d*)([a-zA-Z]+)$");

            if (!match.Success)
            {
                throw new ArgumentException(
                    $"Invalid timeframe format '{timeframe}'. Expected format: [number]unit (e.g., '1h', '5m', '1D', or 'D').",
                    nameof(timeframe)
                );
            }

            // Extract number (default to 1 if not provided)
            var numberStr = match.Groups[1].Value;
            var interval = string.IsNullOrEmpty(numberStr) ? 1 : int.Parse(numberStr);

            // Extract and validate unit
            var unit = match.Groups[2].Value.ToLower();

            // Validate supported timeframe units
            if (!new[] { "m", "h", "d" }.Contains(unit))
            {
                throw new ArgumentException(
                    $"Unsupported timeframe unit '{unit}'. Supported units: m (minutes), h (hours), d (days).",
                    nameof(timeframe)
                );
            }

            if (interval <= 0)
            {
                throw new ArgumentException(
                    $"Timeframe interval must be positive. Got: {interval}",
                    nameof(timeframe)
                );
            }

            return (interval, unit);
        }

        [System.Obsolete(
            "This method is deprecated - use IExchangeRateHistoryService.GetTopMoversAsync instead"
        )]
        public Task<TopMoversResponse> GetTopMoversAsync(string timeframe = "24h")
        {
            // This method is deprecated - use IExchangeRateHistoryService instead
            return Task.FromResult(
                new TopMoversResponse
                {
                    TopMovers = Enumerable.Empty<TopMoverDto>(),
                    Timeframe = timeframe,
                    GeneratedAt = DateTime.UtcNow,
                }
            );
        }

        private class ExchangeRateApiResponse
        {
            public string? Result { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("conversion_rates")]
            public Dictionary<string, decimal> ConversionRates { get; set; } = new();

            [System.Text.Json.Serialization.JsonPropertyName("time_last_update_utc")]
            public string? TimeLastUpdateUtc { get; set; }
        }
    }
}
