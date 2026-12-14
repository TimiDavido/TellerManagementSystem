using Moq;
using Xunit;
using TMS.Application.Interfaces;
using TMS.Application.Services;
using TMS.Domain.Entities;

namespace TMS.UnitTest.Services
{
    public class LogoutServiceTests
    {
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly Mock<IRefreshTokenService> _mockRefreshTokenService;

        private readonly LogoutService _service;

        public LogoutServiceTests()
        {
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();
            _mockRefreshTokenService = new Mock<IRefreshTokenService>();

            _service = new LogoutService(
                _mockRefreshTokenRepository.Object,
                _mockRefreshTokenService.Object);
        }

        [Fact]
        public async Task Logout_WhenTokenIsValid_ShouldRevokeToken()
        {
            string refreshToken = "valid-refresh-token";
            string tokenHash = "hashed-token";

            var storedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                TokenHash = tokenHash,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            _mockRefreshTokenService
                .Setup(service => service.HashToken(refreshToken))
                .Returns(tokenHash);

            _mockRefreshTokenRepository
                .Setup(repo => repo.GetByTokenHash(tokenHash))
                .ReturnsAsync(storedToken);

            await _service.Logout(refreshToken);

            Assert.NotNull(storedToken.RevokedAt);
        }

        [Fact]
        public async Task Logout_WhenTokenDoesNotExist_ShouldReturnWithoutError()
        {
            string refreshToken = "invalid-refresh-token";
            string tokenHash = "hashed-token";

            _mockRefreshTokenService
                .Setup(service => service.HashToken(refreshToken))
                .Returns(tokenHash);

            _mockRefreshTokenRepository
                .Setup(repo => repo.GetByTokenHash(tokenHash))
                .ReturnsAsync((RefreshToken?)null);

            await _service.Logout(refreshToken);
        }

        [Fact]
        public async Task Logout_WhenTokenIsAlreadyRevoked_ShouldReturnWithoutChangingIt()
        {
            string refreshToken = "revoked-refresh-token";
            string tokenHash = "hashed-token";

            var revokedAt = DateTime.UtcNow.AddMinutes(-10);

            var storedToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                TokenHash = tokenHash,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                ExpiresAt = DateTime.UtcNow.AddDays(6),
                RevokedAt = revokedAt
            };

            _mockRefreshTokenService
                .Setup(service => service.HashToken(refreshToken))
                .Returns(tokenHash);

            _mockRefreshTokenRepository
                .Setup(repo => repo.GetByTokenHash(tokenHash))
                .ReturnsAsync(storedToken);

            await _service.Logout(refreshToken);

            Assert.Equal(revokedAt, storedToken.RevokedAt);
        }
    }
}