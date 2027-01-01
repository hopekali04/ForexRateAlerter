using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using ForexRateAlerter.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace ForexRateAlerter.Tests.Services
{
    [TestFixture]
    public class ExchangeRateSyncServiceTests
    {
        [Test]
        public async Task RateFeedDownAtStartup_DoesNotFaultTheService()
        {
            var feed = new FailingFeed();
            await using var services = new ServiceCollection()
                .AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()))
                .BuildServiceProvider();
            using var sync = new ExchangeRateSyncService(
                feed,
                services.GetRequiredService<IServiceScopeFactory>(),
                Options.Create(new ExternalApiSettings()),
                NullLogger<ExchangeRateSyncService>.Instance
            );

            await sync.StartAsync(CancellationToken.None);
            await feed.Called.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Task.Delay(200);

            // A faulted background service stops the whole host.
            Assert.That(sync.ExecuteTask!.IsCompleted, Is.False);

            await sync.StopAsync(CancellationToken.None);
        }

        private sealed class FailingFeed : HttpMessageHandler, IHttpClientFactory
        {
            public TaskCompletionSource Called { get; } = new();

            public HttpClient CreateClient(string name) =>
                new(this, disposeHandler: false) { BaseAddress = new Uri("http://rates.test/") };

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken
            )
            {
                Called.TrySetResult();
                throw new HttpRequestException("feed is down");
            }
        }
    }
}
