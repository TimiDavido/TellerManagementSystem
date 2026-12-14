using Moq;
using TMS.Application.DTOs;
using TMS.Application.Interfaces;
using TMS.Application.Services;

namespace TMS.UnitTest.Services
{
    public class UserServiceTests
    {
        private readonly Mock<IPasswordHashingService> _mockPasswordHashingService;
        private readonly Mock<ITemporaryPasswordService> _mockTemporaryPasswordService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<IUserRepository> _mockUserRepository;

        private readonly UserService _service;

        public UserServiceTests()
        {
            _mockPasswordHashingService = new Mock<IPasswordHashingService>();
            _mockTemporaryPasswordService = new Mock<ITemporaryPasswordService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockUserRepository = new Mock<IUserRepository>();

            _service = new UserService(
                _mockPasswordHashingService.Object,
                _mockTemporaryPasswordService.Object,
                _mockEmailService.Object,
                _mockUserRepository.Object
            );
        }

        [Fact]
        public async Task CreateUser_WithValidDetails_ShouldReturnCreatedUser()
        {
            Guid createdBy = Guid.NewGuid();

            string temporaryPassword = "TempPassword123!";
            string hashedPassword = "hashedPassword";
            var createUserDto = new CreateUserDto
            {
                FirstName = "Timi",
                LastName = "David",
                Email = "Timi@example.com"
            };

            var createdUser = new UserDto
            {
                Id = Guid.NewGuid(),
                FirstName = createUserDto.FirstName,
                LastName = createUserDto.LastName,
                Email = createUserDto.Email,
                RoleId = 1,
                AccountStatus = "ACTIVE",
                CreatedBy = createdBy
            };

            _mockTemporaryPasswordService.Setup(service => service.GeneratePassword()).Returns(temporaryPassword);

            _mockPasswordHashingService.Setup(service => service.HashPassword(temporaryPassword)).Returns(hashedPassword);

            _mockUserRepository.Setup(repo => repo.CreateUser(createUserDto, createdBy, hashedPassword)).ReturnsAsync(createdUser);

            _mockEmailService.Setup(service => service.SendEmail(It.IsAny<SendSingleEmailRequest>())).ReturnsAsync(new SendSingleEmailResponse());

            var result = await _service.CreateUser(createUserDto, createdBy);

            Assert.NotNull(result);

            Assert.Equal(createdUser.Id, result.Id);

            Assert.Equal(createdUser.FirstName, result.FirstName);

            Assert.Equal(createdUser.LastName, result.LastName);

            Assert.Equal(createdUser.Email, result.Email);

            Assert.Equal(createdUser.RoleId, result.RoleId);

            Assert.Equal(createdUser.AccountStatus, result.AccountStatus);

            Assert.Equal(createdUser.CreatedBy, result.CreatedBy);
        }

        [Fact]
        public async Task CreateUser_WhenRepositoryFails_ShouldThrowException()
        {
            Guid createdBy = Guid.NewGuid();
            string temporaryPassword = "TempPassword123!";
            string hashedPassword = "hashedPassword";
            var createUserDto = new CreateUserDto
            {
                FirstName = "Timi",
                LastName = "David",
                Email = "Timi@example.com"
            };

            _mockTemporaryPasswordService.Setup(service => service.GeneratePassword()).Returns(temporaryPassword);

            _mockPasswordHashingService.Setup(service => service.HashPassword(temporaryPassword)).Returns(hashedPassword);

            _mockUserRepository.Setup(repo => repo.CreateUser(createUserDto, createdBy, hashedPassword)).ThrowsAsync(new InvalidOperationException("User creation failed."));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateUser(createUserDto, createdBy));

            Assert.Equal("User creation failed.", exception.Message);
        }
    }
}