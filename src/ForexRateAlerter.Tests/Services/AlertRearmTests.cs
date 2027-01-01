using ForexRateAlerter.Core.Interfaces;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using ForexRateAlerter.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace ForexRateAlerter.Tests.Services
{
    [TestFixture]
    public class AlertRearmTests
    {
        private ApplicationDbContext _context = null!;
        private Mock<IExchangeRateService> _rates = null!;
        private Mock<IEmailService> _email = null!;
        private AlertService _service = null!;
        private Alert _alert = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options
            );
            _rates = new Mock<IExchangeRateService>();
            _email = new Mock<IEmailService>();
            EmailSucceeds(true);
            _service = new AlertService(_context, _rates.Object, _email.Object, NullLogger<AlertService>.Instance);

            _alert = new Alert
            {
                User = new User { Email = "a@example.com", PasswordHash = "x", FirstName = "A", LastName = "B" },
                BaseCurrency = "USD",
                TargetCurrency = "MWK",
                Condition = AlertCondition.GreaterThan,
                TargetRate = 1700m,
                UpdatedAt = DateTime.UtcNow.AddDays(-1),
            };
            _context.Alerts.Add(_alert);
            _context.SaveChanges();
        }

        [TearDown]
        public void TearDown() => _context.Dispose();

        private void EmailSucceeds(bool result) =>
            _email
                .Setup(e => e.SendAlertEmailAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                    It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<string>()))
                .ReturnsAsync(result);

        private async Task Pass(decimal rate)
        {
            _context.ExchangeRateHistory.Add(
                new ExchangeRateHistory { BaseCurrency = "USD", TargetCurrency = "MWK", Rate = rate, CreatedAt = DateTime.UtcNow }
            );
            _context.SaveChanges();
            _rates.Setup(r => r.GetLatestRateAsync("USD", "MWK")).ReturnsAsync(new ExchangeRate { Rate = rate });
            await _service.ProcessAlertsAsync();
        }

        private void AssertEmails(int count) =>
            _email.Verify(
                e => e.SendAlertEmailAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                    It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<string>()),
                Times.Exactly(count)
            );

        [Test]
        public async Task ConditionStaysMet_SendsOneEmail()
        {
            await Pass(1750m);
            await Pass(1751m);
            await Pass(1752m);
            AssertEmails(1);
        }

        [Test]
        public async Task RateLeavesAndReturns_SendsAgain()
        {
            await Pass(1750m);
            await Pass(1690m);
            await Pass(1750m);
            AssertEmails(2);
        }

        [Test]
        public async Task EditedAlert_SendsAgain()
        {
            await Pass(1750m);
            _alert.UpdatedAt = DateTime.UtcNow;
            _context.SaveChanges();
            await Pass(1751m);
            AssertEmails(2);
        }

        [Test]
        public async Task FailedEmail_IsRetried()
        {
            EmailSucceeds(false);
            await Pass(1750m);
            EmailSucceeds(true);
            await Pass(1751m);
            await Pass(1752m);
            AssertEmails(2);
        }

        [Test]
        public async Task DeactivatedUser_GetsNoEmail()
        {
            _alert.User.IsActive = false;
            _context.SaveChanges();
            await Pass(1750m);
            AssertEmails(0);
        }
    }
}
