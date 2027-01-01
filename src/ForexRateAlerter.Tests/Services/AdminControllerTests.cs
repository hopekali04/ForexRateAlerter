using ForexRateAlerter.Api.Controllers;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ForexRateAlerter.Tests.Services
{
    [TestFixture]
    public class AdminControllerTests
    {
        private ApplicationDbContext _context = null!;
        private AdminController _controller = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options
            );
            _controller = new AdminController(_context);
        }

        [TearDown]
        public void TearDown() => _context.Dispose();

        private User AddAdmin(string email)
        {
            var admin = new User { Email = email, PasswordHash = "x", FirstName = "A", LastName = "B", Role = UserRole.Admin };
            _context.Users.Add(admin);
            _context.SaveChanges();
            return admin;
        }

        private static UpdateUserDto Update(User user, string role, bool isActive) =>
            new() { Email = user.Email, FirstName = "A", LastName = "B", Role = role, IsActive = isActive };

        [TestCase("User", true)]
        [TestCase("Admin", false)]
        public async Task UpdateUser_LastAdmin_CannotBeDemotedOrDeactivated(string role, bool isActive)
        {
            var admin = AddAdmin("one@example.com");

            Assert.That(await _controller.UpdateUser(admin.Id, Update(admin, role, isActive)), Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(admin.Role == UserRole.Admin && admin.IsActive, Is.True);
        }

        [Test]
        public async Task UpdateUser_WithAnotherAdmin_CanBeDemoted()
        {
            AddAdmin("one@example.com");
            var admin = AddAdmin("two@example.com");

            Assert.That(await _controller.UpdateUser(admin.Id, Update(admin, "User", true)), Is.InstanceOf<OkObjectResult>());
        }

        [TestCase("Banana")]
        [TestCase("99")]
        public async Task CreateUser_UnknownRole_IsRejected(string role)
        {
            var dto = new CreateUserDto { Email = "x@example.com", Password = "x", FirstName = "A", LastName = "B", Role = role };

            Assert.That(await _controller.CreateUser(dto), Is.InstanceOf<BadRequestObjectResult>());
        }
    }
}
