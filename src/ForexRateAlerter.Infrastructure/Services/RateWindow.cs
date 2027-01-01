using ForexRateAlerter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ForexRateAlerter.Infrastructure.Services
{
    /// <summary>Open, high and low of a currency pair over a period, taken from the rate history.</summary>
    internal sealed record RateWindow(decimal Open, decimal High, decimal Low)
    {
        // History only records changes, so the rate in force when a period opened may have been stored
        // some time earlier (e.g. over a weekend). Look back this far for it.
        private static readonly TimeSpan BaselineLookback = TimeSpan.FromDays(7);

        /// <summary>
        /// Loads the window starting at <paramref name="from"/> for every pair with history. The open is the rate
        /// in force at that moment, or the first one recorded after it when there is nothing earlier.
        /// </summary>
        public static async Task<Dictionary<(string Base, string Target), RateWindow>> LoadAsync(
            ApplicationDbContext context,
            DateTime from
        )
        {
            var baselineFrom = from - BaselineLookback;

            var baselines = await context
                .ExchangeRateHistory.Where(r => r.CreatedAt >= baselineFrom && r.CreatedAt <= from)
                .GroupBy(r => new { r.BaseCurrency, r.TargetCurrency })
                .Select(g => new
                {
                    g.Key.BaseCurrency,
                    g.Key.TargetCurrency,
                    Rate = g.OrderByDescending(r => r.CreatedAt).First().Rate,
                })
                .ToListAsync();

            var changes = await context
                .ExchangeRateHistory.Where(r => r.CreatedAt > from)
                .GroupBy(r => new { r.BaseCurrency, r.TargetCurrency })
                .Select(g => new
                {
                    g.Key.BaseCurrency,
                    g.Key.TargetCurrency,
                    First = g.OrderBy(r => r.CreatedAt).First().Rate,
                    High = g.Max(r => r.Rate),
                    Low = g.Min(r => r.Rate),
                })
                .ToListAsync();

            var windows = baselines.ToDictionary(
                b => (b.BaseCurrency, b.TargetCurrency),
                b => new RateWindow(b.Rate, b.Rate, b.Rate)
            );

            foreach (var c in changes)
            {
                var key = (c.BaseCurrency, c.TargetCurrency);
                windows[key] = windows.TryGetValue(key, out var w)
                    ? new RateWindow(w.Open, Math.Max(w.Open, c.High), Math.Min(w.Open, c.Low))
                    : new RateWindow(c.First, c.High, c.Low);
            }

            return windows;
        }

        public decimal ChangePercent(decimal current) => Open == 0 ? 0 : (current - Open) / Open * 100;
    }
}
