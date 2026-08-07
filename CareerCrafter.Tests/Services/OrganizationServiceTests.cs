using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace CareerCrafter.Tests.Services
{
    [TestFixture]
    public class OrganizationServiceTests
    {
        private Mock<IOrganizationRepository> _organizationRepoMock = null!;
        private Mock<INotificationService> _notificationServiceMock = null!;
        private Mock<IEmailService> _emailServiceMock = null!;
        private Mock<ILogger<OrganizationService>> _loggerMock = null!;
        private OrganizationService _organizationService = null!;

        [SetUp]
        public void SetUp()
        {
            _organizationRepoMock = new Mock<IOrganizationRepository>();
            _notificationServiceMock = new Mock<INotificationService>();
            _emailServiceMock = new Mock<IEmailService>();
            _loggerMock = new Mock<ILogger<OrganizationService>>();

            _organizationService = new OrganizationService(
                _organizationRepoMock.Object,
                _notificationServiceMock.Object,
                _emailServiceMock.Object,
                _loggerMock.Object);
        }

        private static Organization BuildOrganization(int id, string status, int? adminUserId = 42)
        {
            var organization = new Organization
            {
                OrganizationId = id,
                Name = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.example",
                VerificationStatus = status,
                EmployerProfiles = new List<EmployerProfile>(),
                JobListings = new List<JobListing>(),
                EmployeeOrganizations = new List<EmployeeOrganization>()
            };

            if (adminUserId.HasValue)
            {
                organization.OrganizationAdminProfile = new OrganizationAdminProfile
                {
                    UserId = adminUserId.Value,
                    OrganizationId = id,
                    User = new User
                    {
                        UserId = adminUserId.Value,
                        FullName = "Priya Sharma",
                        Email = "priya.sharma@hexaware.example",
                        PasswordHash = "hash",
                        Role = "OrganizationAdmin"
                    }
                };
            }

            return organization;
        }

        [Test]
        public async Task GetAllAsync_NoFilter_ReturnsAllAsSummaryDtos()
        {
            var organizations = new List<Organization>
            {
                BuildOrganization(1, "Pending"),
                BuildOrganization(2, "Approved")
            };

            _organizationRepoMock.Setup(r => r.GetAllAsync(null)).ReturnsAsync(organizations);

            var result = await _organizationService.GetAllAsync(null);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].AdminFullName, Is.EqualTo("Priya Sharma"));
        }

        [Test]
        public void GetAllAsync_InvalidStatusFilter_ThrowsValidationException()
        {
            Assert.ThrowsAsync<ValidationException>(async () =>
                await _organizationService.GetAllAsync("NotARealStatus"));
        }

        [Test]
        public void GetByIdAsync_NotFound_ThrowsNotFoundException()
        {
            _organizationRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Organization?)null);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _organizationService.GetByIdAsync(99));
        }

        [Test]
        public async Task ApproveAsync_PendingOrganization_SetsApprovedAndNotifiesAdmin()
        {
            var organization = BuildOrganization(1, "Pending");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _organizationRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _organizationService.ApproveAsync(1);

            Assert.That(result.VerificationStatus, Is.EqualTo("Approved"));
            Assert.That(organization.VerifiedAt, Is.Not.Null);

            _organizationRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(42, It.IsAny<string>()), Times.Once);
            _emailServiceMock.Verify(e => e.SendEmailAsync(
                "priya.sharma@hexaware.example", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void ApproveAsync_AlreadyApproved_ThrowsValidationException()
        {
            var organization = BuildOrganization(1, "Approved");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _organizationService.ApproveAsync(1));

            _organizationRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task RejectAsync_PendingOrganization_SetsRejectedWithReason()
        {
            var organization = BuildOrganization(1, "Pending");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _organizationRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _organizationService.RejectAsync(1, new RejectOrganizationDto
            {
                Reason = "Official email domain could not be verified."
            });

            Assert.That(result.VerificationStatus, Is.EqualTo("Rejected"));
            Assert.That(result.RejectionReason, Is.EqualTo("Official email domain could not be verified."));
        }

        [Test]
        public void RejectAsync_NotPending_ThrowsValidationException()
        {
            var organization = BuildOrganization(1, "Approved");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _organizationService.RejectAsync(1, new RejectOrganizationDto { Reason = "Any reason" }));
        }

        [Test]
        public async Task SuspendAsync_ApprovedOrganization_SetsSuspendedWithReason()
        {
            var organization = BuildOrganization(1, "Approved");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _organizationRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _organizationService.SuspendAsync(1, new SuspendOrganizationDto
            {
                Reason = "Repeated policy violations."
            });

            Assert.That(result.VerificationStatus, Is.EqualTo("Suspended"));
            Assert.That(result.RejectionReason, Is.EqualTo("Repeated policy violations."));
        }

        [Test]
        public void SuspendAsync_NotApproved_ThrowsValidationException()
        {
            var organization = BuildOrganization(1, "Pending");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _organizationService.SuspendAsync(1, new SuspendOrganizationDto { Reason = "Any reason" }));
        }

        [Test]
        public async Task ReactivateAsync_SuspendedOrganization_SetsApprovedAndClearsReason()
        {
            var organization = BuildOrganization(1, "Suspended");
            organization.RejectionReason = "Repeated policy violations.";
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _organizationRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _organizationService.ReactivateAsync(1);

            Assert.That(result.VerificationStatus, Is.EqualTo("Approved"));
            Assert.That(result.RejectionReason, Is.Null);
        }

        [Test]
        public void ReactivateAsync_NotSuspended_ThrowsValidationException()
        {
            var organization = BuildOrganization(1, "Approved");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _organizationService.ReactivateAsync(1));
        }

        [Test]
        public async Task ApproveAsync_NoOrganizationAdminProfile_StillApprovesWithoutNotifying()
        {
            var organization = BuildOrganization(1, "Pending", adminUserId: null);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _organizationRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _organizationService.ApproveAsync(1);

            Assert.That(result.VerificationStatus, Is.EqualTo("Approved"));
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            _emailServiceMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetAnalyticsAsync_AggregatesCountsByStatusAndApprovedActivity()
        {
            var approvedOrg = BuildOrganization(1, "Approved");
            approvedOrg.EmployerProfiles.Add(new EmployerProfile { EmployerProfileId = 1, OrganizationId = 1 });
            approvedOrg.JobListings.Add(new JobListing { JobId = 1, OrganizationId = 1, Title = "SDE", Description = "d", IsActive = true });
            approvedOrg.JobListings.Add(new JobListing { JobId = 2, OrganizationId = 1, Title = "QA", Description = "d", IsActive = false });
            approvedOrg.EmployeeOrganizations.Add(new EmployeeOrganization { EmployeeOrganizationId = 1, OrganizationId = 1, Status = "Approved" });

            var organizations = new List<Organization>
            {
                approvedOrg,
                BuildOrganization(2, "Pending"),
                BuildOrganization(3, "Rejected"),
                BuildOrganization(4, "Suspended")
            };

            _organizationRepoMock.Setup(r => r.GetAllAsync(null)).ReturnsAsync(organizations);

            var result = await _organizationService.GetAnalyticsAsync();

            Assert.That(result.TotalOrganizations, Is.EqualTo(4));
            Assert.That(result.PendingCount, Is.EqualTo(1));
            Assert.That(result.ApprovedCount, Is.EqualTo(1));
            Assert.That(result.RejectedCount, Is.EqualTo(1));
            Assert.That(result.SuspendedCount, Is.EqualTo(1));
            Assert.That(result.TotalApprovedEmployers, Is.EqualTo(1));
            Assert.That(result.TotalActiveJobListings, Is.EqualTo(1));
            Assert.That(result.TotalApprovedInternalEmployees, Is.EqualTo(1));
        }
    }
}
