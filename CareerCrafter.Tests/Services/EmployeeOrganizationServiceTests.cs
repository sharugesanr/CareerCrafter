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
    public class EmployeeOrganizationServiceTests
    {
        private Mock<IEmployeeOrganizationRepository> _employeeOrgRepoMock = null!;
        private Mock<IOrganizationRepository> _organizationRepoMock = null!;
        private Mock<IEmployerRepository> _employerRepoMock = null!;
        private Mock<IJobSeekerRepository> _jobSeekerRepoMock = null!;
        private Mock<IDepartmentRepository> _departmentRepoMock = null!;
        private Mock<INotificationService> _notificationServiceMock = null!;
        private Mock<IEmailService> _emailServiceMock = null!;
        private Mock<ILogger<EmployeeOrganizationService>> _loggerMock = null!;
        private EmployeeOrganizationService _service = null!;

        [SetUp]
        public void SetUp()
        {
            _employeeOrgRepoMock = new Mock<IEmployeeOrganizationRepository>();
            _organizationRepoMock = new Mock<IOrganizationRepository>();
            _employerRepoMock = new Mock<IEmployerRepository>();
            _jobSeekerRepoMock = new Mock<IJobSeekerRepository>();
            _departmentRepoMock = new Mock<IDepartmentRepository>();
            _notificationServiceMock = new Mock<INotificationService>();
            _emailServiceMock = new Mock<IEmailService>();
            _loggerMock = new Mock<ILogger<EmployeeOrganizationService>>();

            _service = new EmployeeOrganizationService(
                _employeeOrgRepoMock.Object,
                _organizationRepoMock.Object,
                _employerRepoMock.Object,
                _jobSeekerRepoMock.Object,
                _departmentRepoMock.Object,
                _notificationServiceMock.Object,
                _emailServiceMock.Object,
                _loggerMock.Object);
        }

        private static Organization BuildOrganization(int id, string status = "Approved", int? adminUserId = 42)
        {
            var organization = new Organization
            {
                OrganizationId = id,
                Name = "Hexaware Technologies",
                OfficialEmail = $"hr{id}@hexaware.example",
                VerificationStatus = status
            };

            if (adminUserId.HasValue)
            {
                organization.OrganizationAdminProfile = new OrganizationAdminProfile
                {
                    UserId = adminUserId.Value,
                    OrganizationId = id,
                    User = new User { UserId = adminUserId.Value, FullName = "Priya Sharma", Email = "priya.sharma@hexaware.example", PasswordHash = "hash", Role = "OrganizationAdmin" }
                };
            }

            return organization;
        }

        private static EmployerProfile BuildEmployer(int id, int organizationId, string status = "Active")
        {
            return new EmployerProfile
            {
                EmployerProfileId = id,
                OrganizationId = organizationId,
                Status = status,
                CompanyName = "Hexaware Technologies",
                Designation = "Senior Recruiter",
                User = new User { UserId = 100 + id, FullName = "Employer " + id, Email = $"employer{id}@hexaware.example", PasswordHash = "hash", Role = "Employer" }
            };
        }

        private static JobSeekerProfile BuildJobSeeker(int id, int userId = 1)
        {
            return new JobSeekerProfile
            {
                JobSeekerProfileId = id,
                UserId = userId,
                User = new User { UserId = userId, FullName = "Candidate " + id, Email = $"candidate{id}@test.com", PasswordHash = "hash", Role = "JobSeeker" }
            };
        }

        private static EmployeeOrganization BuildRequest(int id, int jobSeekerProfileId, int organizationId, int employerProfileId, string status = "Pending")
        {
            return new EmployeeOrganization
            {
                EmployeeOrganizationId = id,
                JobSeekerProfileId = jobSeekerProfileId,
                OrganizationId = organizationId,
                EmployerProfileId = employerProfileId,
                Status = status,
                JobSeekerProfile = BuildJobSeeker(jobSeekerProfileId),
                Organization = BuildOrganization(organizationId),
                EmployerProfile = BuildEmployer(employerProfileId, organizationId)
            };
        }

        [Test]
        public async Task GetJoinableOrganizationsAsync_ReturnsApprovedOrganizationsOnly()
        {
            var organizations = new List<Organization> { BuildOrganization(1), BuildOrganization(2) };
            _organizationRepoMock.Setup(r => r.GetAllAsync("Approved")).ReturnsAsync(organizations);

            var result = await _service.GetJoinableOrganizationsAsync();

            Assert.That(result.Count, Is.EqualTo(2));
            _organizationRepoMock.Verify(r => r.GetAllAsync("Approved"), Times.Once);
        }

        [Test]
        public async Task GetJoinableEmployersAsync_FiltersToActiveEmployersOnly()
        {
            var organization = BuildOrganization(1);
            var employers = new List<EmployerProfile>
            {
                BuildEmployer(1, 1, "Active"),
                BuildEmployer(2, 1, "Disabled")
            };

            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByOrganizationIdAsync(1)).ReturnsAsync(employers);

            var result = await _service.GetJoinableEmployersAsync(1);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].EmployerProfileId, Is.EqualTo(1));
        }

        [Test]
        public async Task SubmitRequestAsync_ValidRequest_CreatesRequestAndNotifiesAdmin()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organization = BuildOrganization(1);
            var employer = BuildEmployer(1, 1, "Active");

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.HasPendingRequestAsync(5)).ReturnsAsync(false);
            _employeeOrgRepoMock.Setup(r => r.AddAsync(It.IsAny<EmployeeOrganization>())).Returns(Task.CompletedTask);
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var dto = new SubmitEmployeeOrganizationRequestDto { OrganizationId = 1, EmployerProfileId = 1, Notes = "I was hired last week." };

            var result = await _service.SubmitRequestAsync(1, dto);

            Assert.That(result.Status, Is.EqualTo("Pending"));
            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Once);
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(42, It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void SubmitRequestAsync_EmployerBelongsToDifferentOrganization_ThrowsValidationException()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organization = BuildOrganization(1);
            var employerInOtherOrg = BuildEmployer(1, 2, "Active");

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employerInOtherOrg);

            var dto = new SubmitEmployeeOrganizationRequestDto { OrganizationId = 1, EmployerProfileId = 1 };

            Assert.ThrowsAsync<ValidationException>(async () => await _service.SubmitRequestAsync(1, dto));
            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
        }

        [Test]
        public void SubmitRequestAsync_CandidateAlreadyHasPendingRequest_ThrowsValidationException()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organization = BuildOrganization(1);
            var employer = BuildEmployer(1, 1, "Active");

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.HasPendingRequestAsync(5)).ReturnsAsync(true);

            var dto = new SubmitEmployeeOrganizationRequestDto { OrganizationId = 1, EmployerProfileId = 1 };

            Assert.ThrowsAsync<ValidationException>(async () => await _service.SubmitRequestAsync(1, dto));
            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
        }

        [Test]
        public async Task ApproveAsync_PendingRequest_SetsApprovedAndNotifiesCandidate()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.ApproveAsync(1, 1, new ReviewEmployeeOrganizationRequestDto { EmployeeCode = "EMP-001" });

            Assert.That(result.Status, Is.EqualTo("Approved"));
            Assert.That(request.JoinedDate, Is.Not.Null);
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(request.JobSeekerProfile.User.UserId, It.IsAny<string>()), Times.Once);
            _emailServiceMock.Verify(e => e.SendEmailAsync(request.JobSeekerProfile.User.Email, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void ApproveAsync_RequestNotPending_ThrowsValidationException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Approved");
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _service.ApproveAsync(1, 1, new ReviewEmployeeOrganizationRequestDto()));
        }

        [Test]
        public void ApproveAsync_DepartmentBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1);
            var departmentInOtherOrg = new Department { DepartmentId = 9, OrganizationId = 2, Name = "Engineering" };

            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);
            _departmentRepoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(departmentInOtherOrg);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _service.ApproveAsync(1, 1, new ReviewEmployeeOrganizationRequestDto { DepartmentId = 9 }));

            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public void ApproveAsync_RequestBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 2, employerProfileId: 1);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _service.ApproveAsync(1, 1, new ReviewEmployeeOrganizationRequestDto()));
        }

        [Test]
        public async Task RejectAsync_PendingRequest_SetsRejectedWithAdminNotes()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.RejectAsync(1, 1, new RejectEmployeeOrganizationRequestDto { AdminNotes = "Could not verify employment." });

            Assert.That(result.Status, Is.EqualTo("Rejected"));
            Assert.That(result.AdminNotes, Is.EqualTo("Could not verify employment."));
        }

        [Test]
        public void RejectAsync_RequestNotPending_ThrowsValidationException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Rejected");
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _service.RejectAsync(1, 1, new RejectEmployeeOrganizationRequestDto { AdminNotes = "Any reason" }));
        }

        [Test]
        public void RejectAsync_RequestBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 2, employerProfileId: 1);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _service.RejectAsync(1, 1, new RejectEmployeeOrganizationRequestDto { AdminNotes = "Any reason" }));
        }
    }
}
