using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ForexRateAlerter.Core.Interfaces;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using ForexRateAlerter.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using NUnit.Framework;

namespace ForexRateAlerter.Tests.Integration
{
    [TestFixture]
    public class PasswordResetTests
    {
        private const string Key = "test-signing-key-that-is-at-least-32-chars";
        private const string Email = "user@example.com";

        private WebApplicationFactory<Program> _factory = null!;
        private HttpClient _client = null!;
        private Mock<IEmailService> _email = null!;
        private TaskCompletionSource<string> _link = null!;

        [SetUp]
        public async Task SetUp()
        {
            _link = new TaskCompletionSource<string>();
            _email = new Mock<IEmailService>();
            _email
                .Setup(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
                .Callback<string, string, string, TimeSpan>((_, _, link, _) => _link.TrySetResult(link))
                .ReturnsAsync(true);

            var database = Guid.NewGuid().ToString();
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Jwt:Key", Key);
                builder.UseSetting("Jwt:Issuer", "tests");
                builder.UseSetting("Jwt:Audience", "tests");
                builder.UseSetting("App:BaseUrl", "https://fx.example.com/");
                builder.ConfigureTestServices(services =>
                {
                    // The background jobs would call external APIs
                    foreach (var job in services
                        .Where(d => d.ServiceType == typeof(IHostedService)
                            && d.ImplementationType?.Assembly == typeof(ApplicationDbContext).Assembly)
                        .ToList())
                    {
                        services.Remove(job);
                    }
                    services.Remove(services.Single(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)));
                    services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(database));
                    services.AddSingleton(_email.Object);
                });
            });
            _client = _factory.CreateClient();
            (await Post("register", new { email = Email, password = "old-password", firstName = "A", lastName = "B" }))
                .EnsureSuccessStatusCode();
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        private Task<HttpResponseMessage> Post(string action, object body) =>
            _client.PostAsJsonAsync($"/api/auth/{action}", body);

        private async Task<string> RequestToken()
        {
            await Post("forgot-password", new { email = Email });
            return (await _link.Task.WaitAsync(TimeSpan.FromSeconds(10))).Split('#')[1];
        }

        private async Task<HttpStatusCode> LoginStatus(string password) =>
            (await Post("login", new { email = Email, password })).StatusCode;

        private async Task WithUser(Action<User> change)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            change(await db.Users.SingleAsync(u => u.Email == Email));
            await db.SaveChangesAsync();
        }

        [Test]
        public async Task Link_changes_the_password_once()
        {
            var token = await RequestToken();
            Assert.That(_link.Task.Result, Does.StartWith("https://fx.example.com/reset-password#"));

            var first = await Post("reset-password", new { token, password = "new-password" });
            var second = await Post("reset-password", new { token, password = "third-password" });

            Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await LoginStatus("new-password"), Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await LoginStatus("old-password"), Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task Reset_ends_existing_sessions()
        {
            var login = await Post("login", new { email = Email, password = "old-password" });
            var session = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session);
            Assert.That((await _client.GetAsync("/api/alert")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

            await Post("reset-password", new { token = await RequestToken(), password = "new-password" });

            Assert.That((await _client.GetAsync("/api/alert")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task Unknown_address_gets_the_same_answer_and_no_email()
        {
            var known = await Post("forgot-password", new { email = Email });
            await _link.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var unknown = await Post("forgot-password", new { email = "nobody@example.com" });

            Assert.That(unknown.StatusCode, Is.EqualTo(known.StatusCode));
            Assert.That(await unknown.Content.ReadAsStringAsync(), Is.EqualTo(await known.Content.ReadAsStringAsync()));
            await Task.Delay(200);
            VerifyEmails(Times.Once());
        }

        [Test]
        public async Task Repeat_requests_send_one_email()
        {
            await RequestToken();
            await Post("forgot-password", new { email = Email });
            await Task.Delay(200);

            VerifyEmails(Times.Once());
        }

        [Test]
        public async Task Deactivated_account_cannot_reset()
        {
            var token = await RequestToken();
            await WithUser(u => u.IsActive = false);

            var response = await Post("reset-password", new { token, password = "new-password" });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task Short_password_is_rejected()
        {
            var response = await Post("reset-password", new { token = await RequestToken(), password = "short" });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await LoginStatus("old-password"), Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public void Expired_forged_or_altered_tokens_are_invalid()
        {
            var now = DateTimeOffset.UtcNow;
            var user = new User { Id = 7, PasswordHash = "hash" };
            var token = PasswordTokens.CreateReset(user, Key, now.AddHours(1));
            var parts = token.Split('.');

            Assert.That(PasswordTokens.IsValidReset(token, user, Key, now), Is.True);
            Assert.That(PasswordTokens.IsValidReset(token, user, Key, now.AddMinutes(61)), Is.False);
            Assert.That(PasswordTokens.IsValidReset($"{parts[0]}.{long.Parse(parts[1]) + 9999}.{parts[2]}", user, Key, now), Is.False);
            Assert.That(PasswordTokens.IsValidReset(PasswordTokens.CreateReset(user, "another-key", now.AddHours(1)), user, Key, now), Is.False);
            Assert.That(PasswordTokens.IsValidReset(token, new User { Id = 8, PasswordHash = "hash" }, Key, now), Is.False);
            Assert.That(PasswordTokens.IsValidReset("garbage", user, Key, now), Is.False);
        }

        private void VerifyEmails(Times times) =>
            _email.Verify(
                e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()),
                times);
    }
}
