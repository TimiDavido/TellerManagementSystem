using Moq;
using TMS.Application.Interfaces;
using TMS.Application.Services;
using TMS.Domain.Entities;

namespace TMS.UnitTest.Services
{
    public class ChangePasswordServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordHashingService> _mockPasswordHashingService;

        private readonly ChangePasswordService _service;

        public ChangePasswordServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();

            _mockPasswordHashingService = new Mock<IPasswordHashingService>();

            _service = new ChangePasswordService(
                _mockUserRepository.Object,
                _mockPasswordHashingService.Object
            );
        }

        [Fact]
        public async Task ChangePassword_WithNonExistentUser_ShouldReturnFalse()
        {
            Guid userId = Guid.NewGuid();
            string currentPassword = "OldPassword123!";
            string newPassword = "NewPassword123!";

            _mockUserRepository.Setup(repo => repo.GetUserById(userId)).ReturnsAsync(() => null!);

            var result = await _service.ChangePassword(userId, currentPassword, newPassword);

            Assert.False(result);
        }

        [Fact]
        public async Task ChangePassword_WithIncorrectCurrentPassword_ShouldReturnFalse()
        {
            Guid userId = Guid.NewGuid();
            string currentPassword = "WrongPassword123!";
            string newPassword = "NewPassword123!";

            var user = new User
            {
                Id = userId,
                PasswordHash = "hashedPassword"
            };

            _mockUserRepository.Setup(repo => repo.GetUserById(userId)).ReturnsAsync(user);

            _mockPasswordHashingService.Setup(service => service.VerifyPassword(user.PasswordHash, currentPassword)).Returns(false);

            var result = await _service.ChangePassword(userId, currentPassword, newPassword);

            Assert.False(result);
            Assert.Equal("hashedPassword", user.PasswordHash);
        }

        [Fact]
        public async Task ChangePassword_WithCorrectCurrentPassword_ShouldReturnTrue()
        {
            Guid userId = Guid.NewGuid();
            string currentPassword = "OldPassword123!";
            string newPassword = "NewPassword123!";
            string newHashedPassword = "newHashedPassword";

            var user = new User
            {
                Id = userId,
                PasswordHash = "oldHashedPassword"
            };

            _mockUserRepository.Setup(repo => repo.GetUserById(userId)).ReturnsAsync(user);

            _mockPasswordHashingService.Setup(service => service.VerifyPassword(user.PasswordHash, currentPassword)).Returns(true);

            _mockPasswordHashingService.Setup(service => service.HashPassword(newPassword)).Returns(newHashedPassword);

            _mockUserRepository.Setup(repo => repo.UpdateUser(user)).Returns(Task.CompletedTask);


            var result = await _service.ChangePassword(userId, currentPassword, newPassword);

            Assert.True(result);

            Assert.Equal(newHashedPassword, user.PasswordHash);

        }
    }
}