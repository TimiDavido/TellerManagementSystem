using Moq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMS.Application.Interfaces;
using TMS.Application.Services;
using TMS.Domain.Entities;

namespace TMS.UnitTest.Services
{
    public class LoginServiceTests
    {
        private readonly Mock<IPasswordHashingService> _mockPasswordHashingService;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IJwtTokenService> _mockJwtTokenService;
        private readonly Mock<IRefreshTokenService> _mockRefreshTokenService;
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly LoginService _Service;

        public LoginServiceTests()
        {
            _mockPasswordHashingService = new Mock<IPasswordHashingService>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockJwtTokenService = new Mock<IJwtTokenService>();
            _mockRefreshTokenService = new Mock<IRefreshTokenService>();
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();

            _Service = new LoginService(
                _mockPasswordHashingService.Object,
                _mockUserRepository.Object,
                _mockJwtTokenService.Object,
                _mockRefreshTokenService.Object,
                _mockRefreshTokenRepository.Object
            );
        }

        [Fact]
        public async Task Login_WithIncorrectPassword_ShouldThrowException()
        {
            string email = "user@example.com";
            string password = "wrongpassword123!";

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = "hashedpassword",
                AccountStatus = "ACTIVE",
                RoleId = 1
            };

            _mockUserRepository.Setup(repo => repo.GetUserByEmail(email)).ReturnsAsync(user);
            _mockPasswordHashingService.Setup(service => service.VerifyPassword(user.PasswordHash, password)).Returns(false);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _Service.Login(email, password));

            Assert.Equal("Invalid email or password.", exception.Message);
        }

        [Fact]
        public async Task Login_WithoutExistingUser_ShouldThrowException()
        {
            string email = "fakeuser@example.com";
            string password = "Password123!";

            _mockUserRepository.Setup(repo => repo.GetUserByEmail(email)).ReturnsAsync(() => null!);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _Service.Login(email, password));

            Assert.Equal("Invalid email or password.", exception.Message);
        }

        [Fact]
        public async Task Login_WithValidCredentials_ShouldReturnToken()
        {
            string email = "realuser@example.com";
            string password = "Password123!";
            string role = "TELLER";
            string accessToken = "access_token";
            string refreshToken = "refresh_token";
            string refreshTokenHash = "hashed_refresh_token";

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = "hashedpassword",
                AccountStatus = "ACTIVE",
                RoleId = 1
            };

            _mockUserRepository.Setup(repo => repo.GetUserByEmail(email)).ReturnsAsync(user);
            _mockUserRepository.Setup(repo => repo.GetRoleNameById(user.RoleId)).ReturnsAsync(role);
            _mockPasswordHashingService.Setup(service => service.VerifyPassword(user.PasswordHash, password)).Returns(true);
            _mockJwtTokenService.Setup(service => service.GenerateToken(user.Id, user.Email, role)).Returns(accessToken);
            _mockRefreshTokenService.Setup(service => service.GenerateRefreshToken()).Returns(refreshToken);
            _mockRefreshTokenService.Setup(service => service.HashToken(refreshToken)).Returns(refreshTokenHash);
            _mockRefreshTokenRepository.Setup(repo => repo.AddToken(It.IsAny<RefreshToken>())).Returns(Task.CompletedTask);

            var result = await _Service.Login(email, password);

            Assert.NotNull(result);
            Assert.Equal(accessToken, result.AccessToken);
            Assert.Equal(refreshToken, result.RefreshToken);
        }
    }
}
