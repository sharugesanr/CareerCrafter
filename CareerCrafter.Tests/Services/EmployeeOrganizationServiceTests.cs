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
        private Mock<IApplicationRepository> _applicationRepoMock = null!;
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
            _applicationRepoMock = new Mock<IApplicationRepository>();
            _notificationServiceMock = new Mock<INotificationService>();
            _emailServiceMock = new Mock<IEmailService>();
            _loggerMock = new Mock<ILogger<EmployeeOrganizationService>>();

            _service = new EmployeeOrganizationService(
                _employeeOrgRepoMock.Object,
                _organizationRepoMock.Object,
                _employerRepoMock.Object,
                _jobSeekerRepoMock.Object,
                _departmentRepoMock.Object,
                _applicationRepoMock.Object,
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

        /// <summary>A "Hired" Application for a given candidate/employer/organization — backs the Phase 9 hire-gating checks.</summary>
        private static Application BuildHiredApplication(int jobSeekerProfileId, int employerProfileId, int organizationId)
        {
            return new Application
            {
                JobSeekerProfileId = jobSeekerProfileId,
                Status = "Hired",
                Job = new JobListing
                {
                    EmployerProfileId = employerProfileId,
                    EmployerProfile = BuildEmployer(employerProfileId, organizationId)
                }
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
        public async Task GetJoinableOrganizationsAsync_ReturnsOnlyOrganizationsThatHiredThisCandidate()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organizations = new List<Organization> { BuildOrganization(1), BuildOrganization(2), BuildOrganization(3) };
            var hiredApplications = new List<Application>
            {
                BuildHiredApplication(jobSeekerProfileId: 5, employerProfileId: 1, organizationId: 1),
                BuildHiredApplication(jobSeekerProfileId: 5, employerProfileId: 2, organizationId: 2)
            };

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5)).ReturnsAsync(hiredApplications);
            _organizationRepoMock.Setup(r => r.GetAllAsync("Approved")).ReturnsAsync(organizations);

            var result = await _service.GetJoinableOrganizationsAsync(1);

            // Organization 3 hired nobody, so it must not appear even though it's Approved.
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.Select(o => o.OrganizationId), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public async Task GetJoinableOrganizationsAsync_CandidateNeverHired_ReturnsEmptyList()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5)).ReturnsAsync(new List<Application>());

            var result = await _service.GetJoinableOrganizationsAsync(1);

            Assert.That(result, Is.Empty);
            _organizationRepoMock.Verify(r => r.GetAllAsync(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetJoinableEmployersAsync_FiltersToActiveEmployersThatHiredThisCandidate()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organization = BuildOrganization(1);
            var employers = new List<EmployerProfile>
            {
                BuildEmployer(1, 1, "Active"),   // hired the candidate
                BuildEmployer(2, 1, "Active"),   // active, but never hired this candidate
                BuildEmployer(3, 1, "Disabled")  // hired the candidate, but no longer active
            };
            var hiredApplications = new List<Application>
            {
                BuildHiredApplication(jobSeekerProfileId: 5, employerProfileId: 1, organizationId: 1),
                BuildHiredApplication(jobSeekerProfileId: 5, employerProfileId: 3, organizationId: 1)
            };

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5)).ReturnsAsync(hiredApplications);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByOrganizationIdAsync(1)).ReturnsAsync(employers);

            var result = await _service.GetJoinableEmployersAsync(1, 1);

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
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5))
                .ReturnsAsync(new List<Application> { BuildHiredApplication(5, employerProfileId: 1, organizationId: 1) });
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
        public void SubmitRequestAsync_CandidateNeverHiredByThatEmployer_ThrowsValidationException()
        {
            var jobSeeker = BuildJobSeeker(5, userId: 1);
            var organization = BuildOrganization(1);
            var employer = BuildEmployer(1, 1, "Active");

            _jobSeekerRepoMock.Setup(r => r.GetProfileByUserIdAsync(1)).ReturnsAsync(jobSeeker);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            // Candidate has no Hired applications at all — never actually hired by Employer 1.
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5)).ReturnsAsync(new List<Application>());

            var dto = new SubmitEmployeeOrganizationRequestDto { OrganizationId = 1, EmployerProfileId = 1 };

            Assert.ThrowsAsync<ValidationException>(async () => await _service.SubmitRequestAsync(1, dto));
            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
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
            _applicationRepoMock.Setup(r => r.GetHiredApplicationsByJobSeekerAsync(5))
                .ReturnsAsync(new List<Application> { BuildHiredApplication(5, employerProfileId: 1, organizationId: 1) });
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

        // --- RemoveAsync (Enterprise Architecture Refactor, Phase 9 — revoke an internal employee) ---

        [Test]
        public async Task RemoveAsync_ApprovedRequest_SetsRemovedWithAdminNotes()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Approved");
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.RemoveAsync(1, 1, new RemoveEmployeeOrganizationRequestDto { AdminNotes = "Role eliminated." });

            Assert.That(result.Status, Is.EqualTo("Removed"));
            Assert.That(result.AdminNotes, Is.EqualTo("Role eliminated."));
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(request.JobSeekerProfile.User.UserId, It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void RemoveAsync_RequestNotApproved_ThrowsValidationException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Pending");
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _service.RemoveAsync(1, 1, new RemoveEmployeeOrganizationRequestDto { AdminNotes = "Any reason" }));

            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public void RemoveAsync_RequestBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var request = BuildRequest(1, jobSeekerProfileId: 5, organizationId: 2, employerProfileId: 1, status: "Approved");
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(request);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _service.RemoveAsync(1, 1, new RemoveEmployeeOrganizationRequestDto { AdminNotes = "Any reason" }));
        }

        // --- CreateFromHireAsync (Enterprise Architecture Refactor, Phase 5 — hiring-flow trigger) ---

        [Test]
        public async Task CreateFromHireAsync_NoExistingRequest_CreatesApprovedRecordAndNotifies()
        {
            var employer = BuildEmployer(1, 1);
            var reloaded = BuildRequest(10, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Approved");

            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(5)).ReturnsAsync(new List<EmployeeOrganization>());
            _employeeOrgRepoMock.Setup(r => r.AddAsync(It.IsAny<EmployeeOrganization>())).Returns(Task.CompletedTask);
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync(reloaded);

            await _service.CreateFromHireAsync(jobSeekerProfileId: 5, employerProfileId: 1, applicationId: 99, jobTitle: "Backend Developer");

            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.Is<EmployeeOrganization>(e =>
                e.JobSeekerProfileId == 5 && e.OrganizationId == 1 && e.EmployerProfileId == 1 && e.Status == "Approved")), Times.Once);
            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(reloaded.JobSeekerProfile.User.UserId, It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task CreateFromHireAsync_ExistingPendingForSameOrganization_AutoApprovesExistingRequest()
        {
            var employer = BuildEmployer(2, 1);
            var pending = BuildRequest(20, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Pending");
            var reloaded = BuildRequest(20, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 2, status: "Approved");

            _employerRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(5)).ReturnsAsync(new List<EmployeeOrganization> { pending });
            _employeeOrgRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
            _employeeOrgRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(reloaded);

            await _service.CreateFromHireAsync(jobSeekerProfileId: 5, employerProfileId: 2, applicationId: 77, jobTitle: "QA Engineer");

            Assert.That(pending.Status, Is.EqualTo("Approved"));
            Assert.That(pending.EmployerProfileId, Is.EqualTo(2));
            Assert.That(pending.JoinedDate, Is.Not.Null);
            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateFromHireAsync_AlreadyApprovedForSameOrganization_NoOp()
        {
            var employer = BuildEmployer(1, 1);
            var approved = BuildRequest(30, jobSeekerProfileId: 5, organizationId: 1, employerProfileId: 1, status: "Approved");

            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(5)).ReturnsAsync(new List<EmployeeOrganization> { approved });

            await _service.CreateFromHireAsync(jobSeekerProfileId: 5, employerProfileId: 1, applicationId: 55, jobTitle: "Backend Developer");

            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateFromHireAsync_ApprovedForDifferentOrganization_SkipsCreation()
        {
            var employer = BuildEmployer(1, 1);
            var approvedElsewhere = BuildRequest(40, jobSeekerProfileId: 5, organizationId: 2, employerProfileId: 9, status: "Approved");

            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(employer);
            _employeeOrgRepoMock.Setup(r => r.GetByJobSeekerProfileIdAsync(5)).ReturnsAsync(new List<EmployeeOrganization> { approvedElsewhere });

            await _service.CreateFromHireAsync(jobSeekerProfileId: 5, employerProfileId: 1, applicationId: 66, jobTitle: "Backend Developer");

            _employeeOrgRepoMock.Verify(r => r.AddAsync(It.IsAny<EmployeeOrganization>()), Times.Never);
            _employeeOrgRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public void CreateFromHireAsync_EmployerNotFound_ThrowsNotFoundException()
        {
            _employerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync((EmployerProfile?)null);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _service.CreateFromHireAsync(jobSeekerProfileId: 5, employerProfileId: 1, applicationId: 1, jobTitle: "Job"));
        }
    }
}
