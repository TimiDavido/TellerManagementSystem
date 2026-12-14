using Moq;
using TMS.Application.DTOs;
using TMS.Application.Interfaces;
using TMS.Application.Services;
using TMS.Domain.Entities;
using TMS.Domain.Enums;

namespace TMS.UnitTest.Services
{
    public class RequestServicesTest
    {
        private readonly Mock<IRequestRepository> _requestRepository;
        private readonly Mock<IUserRepository> _userRepository;
        private readonly Mock<IEmailService> _emailService;
        private readonly RequestService _requestService;

        public RequestServicesTest()
        {
            _requestRepository = new Mock<IRequestRepository>();
            _userRepository = new Mock<IUserRepository>();
            _emailService = new Mock<IEmailService>();

            _requestService = new RequestService(_requestRepository.Object, _userRepository.Object, _emailService.Object);
        }

        [Fact]
        public async Task CreateRequestAsync_ValidRequest()
        {
            var userId = Guid.NewGuid();

            var user = new User
            {
                Id = userId,
                Email = "test@example.com"
            };

            var dto = new CreateRequestDto
            {
                RequestType = "Withdrawal",
                SubType = "Limit reached",
                Description = "Request to withdraw funds above limit."
            };

            _userRepository.Setup(x => x.GetUserById(userId)).ReturnsAsync(user);

            _requestRepository.Setup(x => x.AddRequestAsync(It.IsAny<Request>())).ReturnsAsync((Request request) => request);

            var result = await _requestService.CreateRequestAsync(userId, dto);

            Assert.NotNull(result);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal("Withdrawal", result.RequestType);
            Assert.Equal("Limit reached", result.SubType);
            Assert.Equal("Request to withdraw funds above limit.", result.Description);
            Assert.Equal("Pending", result.Status.ToString());

            _requestRepository.Verify(x => x.AddRequestAsync(It.Is<Request>(r => r.UserId == userId && r.Email == user.Email && r.Status == RequestStatus.Pending && r.RequestType == "Withdrawal")), Times.Once);
        }

        [Fact]
        public async Task CreateRequestAsync_ValidLeaveRequest()
        {
            var userId = Guid.NewGuid();
            var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)); 
            var endDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)); 

            var user = new User
            {
                Id = userId,
                Email = "test@example.com",
            };

            var dto = new CreateRequestDto
            {
                RequestType = "Leave",
                SubType = "Annual Leave",
                Description = "Annual vacation leave request.",
                LeaveStart = startDate,
                LeaveEnd = endDate
            };

            _userRepository.Setup(x => x.GetUserById(userId)).ReturnsAsync(user);

            _requestRepository.Setup(x => x.AddRequestAsync(It.IsAny<Request>())).ReturnsAsync((Request request) => request);

            var result = await _requestService.CreateRequestAsync(userId, dto);

            Assert.NotNull(result);
            Assert.Equal(startDate, result.LeaveStart);
            Assert.Equal(endDate, result.LeaveEnd);
            Assert.Equal("Pending", result.Status);

            _requestRepository.Verify(x => x.AddRequestAsync(It.Is<Request>(r => r.LeaveStart == startDate && r.LeaveEnd == endDate)), Times.Once);
        }

        [Fact]
        public async Task CreateRequestAsync_UserNotFound()
        {
            var userId = Guid.NewGuid();
            var dto = new CreateRequestDto
            {
                RequestType = "Withdrawal"
            };

            _userRepository.Setup(x => x.GetUserById(userId)).ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _requestService.CreateRequestAsync(userId, dto));

            _requestRepository.Verify(x => x.AddRequestAsync(It.IsAny<Request>()), Times.Never);
        }

        [Fact]
        public async Task CreateRequestAsync_LeaveStartInPast()
        {
            var userId = Guid.NewGuid();

            _userRepository.Setup(x => x.GetUserById(userId)).ReturnsAsync(new User { Id = userId });

            var dto = new CreateRequestDto
            {
                RequestType = "Leave",
                LeaveStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), 
                LeaveEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)) 
            };

            await Assert.ThrowsAsync<ArgumentException>(() => _requestService.CreateRequestAsync(userId, dto));
        }

        [Fact]
        public async Task CreateRequestAsync_LeaveEndBeforeStart()
        {
            var userId = Guid.NewGuid();

            _userRepository.Setup(x => x.GetUserById(userId)).ReturnsAsync(new User { Id = userId });

            var dto = new CreateRequestDto
            {
                RequestType = "Leave",
                LeaveStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)), 
                LeaveEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)) 
            };

            await Assert.ThrowsAsync<ArgumentException>(() => _requestService.CreateRequestAsync(userId, dto));
        }

        [Fact]
        public async Task ApproveRequestAsync_RequestDoesNotExist()
        {
            var requestId = Guid.NewGuid();

            _requestRepository.Setup(x => x.GetRequestsByIdAsync(requestId)).ReturnsAsync((Request?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _requestService.ApproveRequestAsync(requestId, Guid.NewGuid(), "HOP", new ApproveRequestDto { Decision = ApprovalDecision.Approved }));
        }

        [Fact]
        public async Task ApproveRequestAsync_HOPApprovesRequest()
        {
            var request = new Request
            {
                Id = Guid.NewGuid(),
                RequestType = "Leave",
                Status = RequestStatus.Pending,
                Email = "test@example.com"
            };

            var approverId = Guid.NewGuid();

            _requestRepository.Setup(x => x.GetRequestsByIdAsync(request.Id)).ReturnsAsync(request);

            _userRepository.Setup(x => x.GetUserById(approverId)).ReturnsAsync(new User { Id = approverId, RoleId = 1 });

            _requestRepository.Setup(x => x.SaveReviewAsync(It.IsAny<Request>(), It.IsAny<RequestApprovalLog>())).Returns(Task.CompletedTask);

            var result = await _requestService.ApproveRequestAsync(request.Id, approverId, "HOP", new ApproveRequestDto { Decision = ApprovalDecision.Approved });

            Assert.Equal(RequestStatus.PendingIC.ToString(), result.Status);

            _requestRepository.Verify(x => x.SaveReviewAsync(It.Is<Request>(r => r.Id == request.Id && r.Status == RequestStatus.PendingIC), It.Is<RequestApprovalLog>(l => l.RequestId == request.Id && l.ApproverId == approverId && l.RoleId == 1 && l.Decision == ApprovalDecision.Approved)), Times.Once);

            _emailService.Verify(x => x.SendEmail(It.IsAny<SendSingleEmailRequest>()), Times.Never);
        }

        [Fact]
        public async Task ApproveRequestAsync_ICApproveRequest()
        {
            var request = new Request
            {
                Id = Guid.NewGuid(),
                Status = RequestStatus.PendingIC,
                RequestType = "Leave",
                Email = "test@example.com"
            };

            var approverId = Guid.NewGuid();

            _requestRepository.Setup(x => x.GetRequestsByIdAsync(request.Id)).ReturnsAsync(request);

            _userRepository.Setup(x => x.GetUserById(approverId)).ReturnsAsync(new User { Id = approverId, RoleId = 2 });

            _requestRepository.Setup(x => x.SaveReviewAsync(It.IsAny<Request>(), It.IsAny<RequestApprovalLog>())).Returns(Task.CompletedTask);

            _emailService.Setup(x => x.SendEmail(It.IsAny<SendSingleEmailRequest>())).ReturnsAsync(new SendSingleEmailResponse());

            var result = await _requestService.ApproveRequestAsync(request.Id, approverId, "IC", new ApproveRequestDto { Decision = ApprovalDecision.Approved });

            Assert.Equal(RequestStatus.Approved.ToString(), result.Status);

            _requestRepository.Verify(x => x.SaveReviewAsync(It.Is<Request>(r => r.Status == RequestStatus.Approved), It.Is<RequestApprovalLog>(l => l.RequestId == request.Id && l.ApproverId == approverId && l.RoleId == 2 && l.Decision == ApprovalDecision.Approved)), Times.Once);

            _emailService.Verify(x => x.SendEmail(It.IsAny<SendSingleEmailRequest>()), Times.Once);
        }

        [Fact]
        public async Task GetMyRequestsAsync_UserHasRequests()
        {
            var userId = Guid.NewGuid();

            var requests = new List<Request>
            {
                new Request
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Email = "test@example.com",
                    RequestType = "Leave",
                    Status = RequestStatus.Pending
                },
                new Request
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Email = "test@example.com",
                    RequestType = "Withdrawal",
                    Status = RequestStatus.Approved
                }
            };

            _requestRepository.Setup(x => x.GetRequestsByUserIdAsync(userId)).ReturnsAsync(requests);

            var result = await _requestService.GetMyRequestsAsync(userId);

            Assert.Equal(2, result.Count);
            Assert.All(result, request => Assert.Equal(userId, request.UserId));

            _requestRepository.Verify(x => x.GetRequestsByUserIdAsync(userId), Times.Once);
        }

        [Fact]
        public async Task GetMyRequestsAsync_UserHasNoRequests()
        {
            var userId = Guid.NewGuid();

            _requestRepository.Setup(x => x.GetRequestsByUserIdAsync(userId)).ReturnsAsync(new List<Request>());

            var result = await _requestService.GetMyRequestsAsync(userId);

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetPendingRequestsAsync_HOP()
        {
            // Arrange
            var requests = new List<Request>
    {
        new Request
        {
            Id = Guid.NewGuid(),
            RequestType = "Leave",
            Status = RequestStatus.Pending
        }
    };

            _requestRepository.Setup(x => x.GetRequestsByStatusAsync(RequestStatus.Pending)).ReturnsAsync(requests);

            var result = await _requestService.GetPendingRequestsAsync("HOP");

            Assert.Single(result);
            Assert.Equal("Pending", result[0].Status);

            _requestRepository.Verify(x => x.GetRequestsByStatusAsync(RequestStatus.Pending), Times.Once);
        }

        [Fact]
        public async Task GetPendingRequestsAsync_UnauthorizedRole()
        {
            var role = "TELLER";

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _requestService.GetPendingRequestsAsync(role));

            _requestRepository.Verify(x => x.GetRequestsByStatusAsync(It.IsAny<RequestStatus>()), Times.Never);
        }
    }
}