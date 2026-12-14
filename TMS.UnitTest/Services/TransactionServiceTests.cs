using Moq;
using Xunit;
using TMS.Application.DTOs;
using TMS.Application.Interfaces;
using TMS.Application.Services;
using TMS.Domain.Entities;
using TMS.Domain.Enums;

namespace TMS.UnitTest.Services
{
    public class TransactionServiceTests
    {
        private readonly Mock<ITransactionRepository> _mockTransactionRepository;
        private readonly Mock<IAccountValidationService> _mockAccountValidationService;

        private readonly TransactionService _service;

        public TransactionServiceTests()
        {
            _mockTransactionRepository = new Mock<ITransactionRepository>();
            _mockAccountValidationService = new Mock<IAccountValidationService>();

            _service = new TransactionService(
                _mockTransactionRepository.Object,
                _mockAccountValidationService.Object);
        }

        [Fact]
        public async Task CreateTransaction_WhenDepositIsValid_ShouldCreateTransaction()
        {
            var tellerId = Guid.NewGuid();

            var dto = new CreateTransactionDto
            {
                AccountNumber = "1234567890",
                Amount = 5000,
                TransactionType = TransactionType.Deposit,
                Description = "Cash deposit"
            };

            _mockAccountValidationService
                .Setup(service => service.ValidateAccount(dto.AccountNumber))
                .ReturnsAsync(new AccountBalanceResponseDto
                {
                    Result = new AccountDetailsDto
                    {
                        AccTitle = "Timi David",
                        Balance = 10000
                    }
                });

            var result = await _service.CreateTransactionAsync(dto, tellerId);

            Assert.Equal(5000, result.Amount);
            Assert.Equal(TransactionType.Deposit, result.TransactionType);
            Assert.Equal("Timi David", result.AccountName);
            Assert.Equal(tellerId, result.TellerId);
        }

        [Fact]
        public async Task CreateTransaction_WhenWithdrawalIsValid_ShouldCreateTransaction()
        {
            var tellerId = Guid.NewGuid();

            var dto = new CreateTransactionDto
            {
                AccountNumber = "1234567890",
                Amount = 3000,
                TransactionType = TransactionType.Withdraw,
                Description = "Cash withdrawal"
            };

            _mockAccountValidationService
                .Setup(service => service.ValidateAccount(dto.AccountNumber))
                .ReturnsAsync(new AccountBalanceResponseDto
                {
                    Result = new AccountDetailsDto
                    {
                        AccTitle = "Timi David",
                        Balance = 10000
                    }
                });

            var result = await _service.CreateTransactionAsync(dto, tellerId);

            Assert.Equal(3000, result.Amount);
            Assert.Equal(TransactionType.Withdraw, result.TransactionType);
            Assert.Equal(tellerId, result.TellerId);
        }


        [Fact]
        public async Task CreateTransaction_WhenTransactionTypeIsInvalid_ShouldThrowException()
        {
            var dto = new CreateTransactionDto
            {
                Amount = 1000,
                TransactionType = (TransactionType)999
            };

            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _service.CreateTransactionAsync(dto, Guid.NewGuid()));

            Assert.Equal("Invalid transaction type.", exception.Message);
        }

        [Fact]
        public async Task CreateTransaction_WhenAccountValidationFails_ShouldThrowException()
        {
            var dto = new CreateTransactionDto
            {
                AccountNumber = "1234567890",
                Amount = 1000,
                TransactionType = TransactionType.Deposit
            };

            _mockAccountValidationService
                .Setup(service => service.ValidateAccount(dto.AccountNumber))
                .ReturnsAsync(new AccountBalanceResponseDto
                {
                    Result = null
                });

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateTransactionAsync(dto, Guid.NewGuid()));

            Assert.Equal("Account validation failed.", exception.Message);
        }

        [Fact]
        public async Task CreateTransaction_WhenWithdrawalExceedsBalance_ShouldThrowException()
        {
            var dto = new CreateTransactionDto
            {
                AccountNumber = "1234567890",
                Amount = 15000,
                TransactionType = TransactionType.Withdraw
            };

            _mockAccountValidationService
                .Setup(service => service.ValidateAccount(dto.AccountNumber))
                .ReturnsAsync(new AccountBalanceResponseDto
                {
                    Result = new AccountDetailsDto
                    {
                        AccTitle = "Timi David",
                        Balance = 10000
                    }
                });

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateTransactionAsync(dto, Guid.NewGuid()));

            Assert.Equal("Insufficient funds for withdrawal.", exception.Message);
        }

        [Fact]
        public async Task GetTransactionById_WhenTellerAccessesAnotherTellersTransaction_ShouldReturnNull()
        {
            var tellerId = Guid.NewGuid();
            var anotherTellerId = Guid.NewGuid();
            var transactionId = Guid.NewGuid();

            var transaction = new Transaction
            {
                Id = transactionId,
                TellerId = anotherTellerId,
                AccountNumber = "1234567890",
                AccountName = "Timi David",
                Amount = 5000,
                TransactionType = TransactionType.Deposit,
                CreatedAt = DateTime.UtcNow
            };

            _mockTransactionRepository
                .Setup(repo => repo.GetTransactionByIdAsync(transactionId))
                .ReturnsAsync(transaction);

            var result = await _service.GetTransactionByIdAsync(
                transactionId, tellerId, "Teller");

            Assert.Null(result);
        }
    }
}