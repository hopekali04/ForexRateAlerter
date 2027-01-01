using System.Net;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using ForexRateAlerter.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace ForexRateAlerter.Tests.Services
{
    [TestFixture]
    public class RateStatisticsTests
    {
        private ApplicationDbContext _context = null!;
        private ExchangeRateService _rates = null!;
        private ExchangeRateHistoryService _history = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options
            );
            _rates = CreateService(HttpStatusCode.InternalServerError);
            _history = new ExchangeRateHistoryService(
                _context,
                _rates,
                NullLogger<ExchangeRateHistoryService>.Instance
            );
        }

        [TearDown]
        public void TearDown() => _context.Dispose();

        // Mirrors the sync service: one current row per pair, one history row per change.
        private void Seed(string baseCurrency, string target, params (double HoursAgo, decimal Rate)[] changes)
        {
            foreach (var (hoursAgo, rate) in changes)
                _context.ExchangeRateHistory.Add(
                    new ExchangeRateHistory
                    {
                        BaseCurrency = baseCurrency,
                        TargetCurrency = target,
                        Rate = rate,
                        CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo),
                    }
                );
            _context.ExchangeRates.Add(
                new ExchangeRate
                {
                    BaseCurrency = baseCurrency,
                    TargetCurrency = target,
                    Rate = changes[^1].Rate,
                    Timestamp = DateTime.UtcNow,
                }
            );
            _context.SaveChanges();
        }

        [Test]
        public async Task EnrichedRates_UseHistoryAndTheRateInForceWhenTheWindowOpened()
        {
            Seed("USD", "EUR", (50, 0.50m), (30, 1.00m), (10, 1.20m), (5, 0.90m), (1, 1.10m));

            var rate = (await _rates.GetEnrichedRatesAsync()).Single();

            Assert.That(rate.Open24h, Is.EqualTo(1.00m));
            Assert.That(rate.High24h, Is.EqualTo(1.20m));
            Assert.That(rate.Low24h, Is.EqualTo(0.90m));
            Assert.That(rate.Change24h, Is.EqualTo(10m));
        }

        [Test]
        public async Task EnrichedRates_UnchangedFor24Hours_ShowNoChange()
        {
            Seed("USD", "EUR", (60, 0.50m), (30, 1.00m));

            var rate = (await _rates.GetEnrichedRatesAsync()).Single();

            Assert.That(rate.Change24h, Is.Zero);
            Assert.That(rate.High24h, Is.EqualTo(1.00m));
        }

        [Test]
        public async Task TopMovers_ListEachMoveOnce()
        {
            Seed("USD", "MWK", (10, 1000m), (1, 1100m));
            Seed("MWK", "USD", (10, 0.001m), (1, 0.000909m));
            Seed("EUR", "USD", (10, 1.00m), (1, 1.05m));
            Seed("USD", "EUR", (10, 1.00m), (1, 0.952381m));

            var pairs = (await _history.GetTopMoversAsync("24h")).Select(m => m.Pair);

            Assert.That(pairs, Is.EqualTo(new[] { "USD/MWK", "EUR/USD" }));
        }

        [Test]
        public async Task Ohlc_BuildsACandlePerHourThatOpensAtThePreviousClose()
        {
            Seed("USD", "EUR", (3, 1.00m), (2, 1.20m), (1, 1.10m));

            var candles = (await _rates.GetOHLCDataAsync("USD", "EUR", "1h", 100)).ToList();

            Assert.That(candles, Has.Count.EqualTo(3));
            Assert.That(candles[2].Open, Is.EqualTo(1.20m));
            Assert.That(candles[2].High, Is.EqualTo(1.20m));
            Assert.That(candles[2].Close, Is.EqualTo(1.10m));
            Assert.That(candles[2].Time.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public async Task Fetch_WhenEveryRequestFails_ReportsFailure()
        {
            Assert.That(await _rates.FetchAndStoreLatestRatesAsync(), Is.False);
        }

        private ExchangeRateService CreateService(HttpStatusCode status) =>
            new(
                _context,
                new HttpClient(new StubHandler(status)),
                new ConfigurationBuilder()
                    .AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ExchangeRateApi:BaseUrl"] = "http://rates.test",
                            ["ExchangeRateApi:ApiKey"] = "key",
                        }
                    )
                    .Build(),
                NullLogger<ExchangeRateService>.Instance
            );

        private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken
            ) => Task.FromResult(new HttpResponseMessage(status));
        }
    }
}
