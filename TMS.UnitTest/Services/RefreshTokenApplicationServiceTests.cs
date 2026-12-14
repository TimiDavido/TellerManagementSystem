using Moq;

using Xunit;

using TMS.Application.Interfaces;

using TMS.Application.Services;

using TMS.Domain.Entities;

namespace TMS.UnitTest.Services

{
    public class RefreshTokenApplicationServiceTests
    {
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;

        private readonly Mock<IRefreshTokenService> _mockRefreshTokenService;

        private readonly Mock<IUserRepository> _mockUserRepository;

        private readonly Mock<IJwtTokenService> _mockJwtTokenService;

        private readonly RefreshTokenApplicationService _service;

        public RefreshTokenApplicationServiceTests()

        {
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();

            _mockRefreshTokenService = new Mock<IRefreshTokenService>();

            _mockUserRepository = new Mock<IUserRepository>();

            _mockJwtTokenService = new Mock<IJwtTokenService>();

            _service = new RefreshTokenApplicationService(

                _mockRefreshTokenRepository.Object,

                _mockRefreshTokenService.Object,

                _mockUserRepository.Object,

                _mockJwtTokenService.Object);

        }

        [Fact]
        public async Task RefreshToken_WhenTokenDoesNotExist_ShouldThrowException()
        {
            string refreshToken = "invalid-refresh-token";
            string tokenHash = "hashed-refresh-token";

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync((RefreshToken?)null);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("Invalid refresh token.", exception.Message);

        }

        [Fact]
        public async Task RefreshToken_WhenTokenIsRevoked_ShouldThrowException()
        {
            string refreshToken = "my-refresh-token";

            string tokenHash = "hashed-refresh-token";

            var storedToken = new RefreshToken

            {
                Id = Guid.NewGuid(),

                UserId = Guid.NewGuid(),

                TokenHash = tokenHash,

                CreatedAt = DateTime.UtcNow.AddDays(-1),

                ExpiresAt = DateTime.UtcNow.AddDays(6),

                RevokedAt = DateTime.UtcNow.AddHours(-1)

            };

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync(storedToken);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("Refresh token has been revoked.", exception.Message);

        }
        [Fact]
        public async Task RefreshToken_WhenTokenHasExpired_ShouldThrowException()
        {
            string refreshToken = "my-refresh-token";

            string tokenHash = "hashed-refresh-token";

            var storedToken = new RefreshToken

            {
                Id = Guid.NewGuid(),

                UserId = Guid.NewGuid(),

                TokenHash = tokenHash,

                CreatedAt = DateTime.UtcNow.AddDays(-10),

                ExpiresAt = DateTime.UtcNow.AddDays(-1),

                RevokedAt = null
            };

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync(storedToken);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("Refresh token has expired.", exception.Message);

        }

        [Fact]
        public async Task RefreshToken_WhenUserDoesNotExist_ShouldThrowException()
        {
            string refreshToken = "my-refresh-token";

            string tokenHash = "hashed-refresh-token";

            Guid userId = Guid.NewGuid();

            var storedToken = new RefreshToken

            {

                Id = Guid.NewGuid(),

                UserId = userId,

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

            _mockUserRepository

                .Setup(repo => repo.GetUserById(userId))

                .ReturnsAsync((User?)null);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("User not found.", exception.Message);

        }

        [Fact]
        public async Task RefreshToken_WhenUserAccountIsNotActive_ShouldThrowException()
        {
            string refreshToken = "my-refresh-token";

            string tokenHash = "hashed-refresh-token";

            Guid userId = Guid.NewGuid();

            var storedToken = new RefreshToken

            {
                Id = Guid.NewGuid(),

                UserId = userId,

                TokenHash = tokenHash,

                CreatedAt = DateTime.UtcNow,

                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            var user = new User

            {
                Id = userId,

                RoleId = 1,

                Email = "john@example.com",

                AccountStatus = "INACTIVE"
            };

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync(storedToken);

            _mockUserRepository

                .Setup(repo => repo.GetUserById(userId))

                .ReturnsAsync(user);

            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("Account is not active.", exception.Message);

        }
        [Fact]
        public async Task RefreshToken_WhenUserRoleDoesNotExist_ShouldThrowException()
        {
            string refreshToken = "my-refresh-token";

            string tokenHash = "hashed-refresh-token";

            Guid userId = Guid.NewGuid();

            int roleId = 1;

            var storedToken = new RefreshToken

            {
                Id = Guid.NewGuid(),

                UserId = userId,

                TokenHash = tokenHash,

                CreatedAt = DateTime.UtcNow,

                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            var user = new User
            {
                Id = userId,

                RoleId = roleId,

                Email = "john@example.com",

                AccountStatus = "ACTIVE"
            };

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync(storedToken);

            _mockUserRepository

                .Setup(repo => repo.GetUserById(userId))

                .ReturnsAsync(user);

            _mockUserRepository

                .Setup(repo => repo.GetRoleNameById(roleId))

                .ReturnsAsync((string?)null);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(

                () => _service.RefreshToken(refreshToken));

            Assert.Equal("User role not found.", exception.Message);

        }

        [Fact]
        public async Task RefreshToken_WhenTokenIsValid_ShouldReturnNewTokens()
        {
            string refreshToken = "old-refresh-token";

            string tokenHash = "old-token-hash";

            string newRefreshToken = "new-refresh-token";

            string newRefreshTokenHash = "new-token-hash";

            string newAccessToken = "new-access-token";

            Guid userId = Guid.NewGuid();

            int roleId = 1;

            var storedToken = new RefreshToken

            {
                Id = Guid.NewGuid(),

                UserId = userId,

                TokenHash = tokenHash,

                CreatedAt = DateTime.UtcNow.AddDays(-1),

                ExpiresAt = DateTime.UtcNow.AddDays(6)
            };

            var user = new User

            {
                Id = userId,

                RoleId = roleId,

                Email = "john@example.com",

                AccountStatus = "ACTIVE"
            };

            _mockRefreshTokenService

                .Setup(service => service.HashToken(refreshToken))

                .Returns(tokenHash);

            _mockRefreshTokenRepository

                .Setup(repo => repo.GetByTokenHash(tokenHash))

                .ReturnsAsync(storedToken);

            _mockUserRepository

                .Setup(repo => repo.GetUserById(userId))

                .ReturnsAsync(user);

            _mockUserRepository

                .Setup(repo => repo.GetRoleNameById(roleId))

                .ReturnsAsync("TELLER");

            _mockJwtTokenService

                .Setup(service => service.GenerateToken(userId, user.Email, "TELLER"))

                .Returns(newAccessToken);

            _mockRefreshTokenService

                .Setup(service => service.GenerateRefreshToken())

                .Returns(newRefreshToken);

            _mockRefreshTokenService

                .Setup(service => service.HashToken(newRefreshToken))

                .Returns(newRefreshTokenHash);

            var result = await _service.RefreshToken(refreshToken);

            Assert.Equal(newAccessToken, result.AccessToken);

            Assert.Equal(newRefreshToken, result.RefreshToken);

            Assert.NotNull(storedToken.RevokedAt);

        }
    }
}
