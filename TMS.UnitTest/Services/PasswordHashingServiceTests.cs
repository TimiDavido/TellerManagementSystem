using System;
using System.Collections.Generic;
using System.Text;
using TMS.Application.Services;

namespace TMS.UnitTest.Services
{
    public class PasswordHashingServiceTests
    {
        private readonly PasswordHashingService _service;

        public PasswordHashingServiceTests()
        {
            _service = new PasswordHashingService();
        }

        [Fact]
        public void HashPassword_ShouldReturnHashedPassword()
        {
            string password = "Password123!";

            string result = _service.HashPassword(password);

            Assert.False(string.IsNullOrWhiteSpace(result));
            Assert.NotEqual(password, result);
        }

        [Fact]
        public void VerifyPassword_ShouldReturnTrueForValidPassword()
        {
            string password = "Password123!";
            string hashedPassword = _service.HashPassword(password);

            bool result = _service.VerifyPassword(hashedPassword, password);

            Assert.True(result);
        }

        [Fact]
        public void VerifyPassword_ShouldReturnFalseForInvalidPassword()
        {
            string password = "Password123!";
            string wrongPassword = "WrongPassword!";
            string hashedPassword = _service.HashPassword(password);

            bool result = _service.VerifyPassword(hashedPassword, wrongPassword);

            Assert.False(result);
        }
    }
}
