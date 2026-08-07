using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Tests.Services
{
    [TestFixture]
    public class EmployerServiceTests
    {
        private Mock<IEmployerRepository> _repoMock = null!;
        private Mock<IAuthRepository> _authRepoMock = null!;
        private Mock<IOrganizationRepository> _organizationRepoMock = null!;
        private Mock<IDepartmentRepository> _departmentRepoMock = null!;
        private Mock<INotificationService> _notificationServiceMock = null!;
        private Mock<IEmailService> _emailServiceMock = null!;
        private Mock<ILogger<EmployerService>> _loggerMock = null!;
        private EmployerService _service = null!;

        [SetUp]
        public void SetUp()
        {
            _repoMock = new Mock<IEmployerRepository>();
            _authRepoMock = new Mock<IAuthRepository>();
            _organizationRepoMock = new Mock<IOrganizationRepository>();
            _departmentRepoMock = new Mock<IDepartmentRepository>();
            _notificationServiceMock = new Mock<INotificationService>();
            _emailServiceMock = new Mock<IEmailService>();
            _loggerMock = new Mock<ILogger<EmployerService>>();

            _service = new EmployerService(
                _repoMock.Object,
                _authRepoMock.Object,
                _organizationRepoMock.Object,
                _departmentRepoMock.Object,
                _notificationServiceMock.Object,
                _emailServiceMock.Object,
                _loggerMock.Object);
        }

        private static EmployerProfile CreateProfile(int profileId = 1, int userId = 1, int organizationId = 1, string status = "Active")
        {
            return new EmployerProfile
            {
                EmployerProfileId = profileId,
                UserId = userId,
                OrganizationId = organizationId,
                Status = status,
                CompanyName = "TestCorp",
                Industry = "IT",
                Website = "https://testcorp.com",
                Location = "Chennai",
                Description = "A test company",
                User = new User
                {
                    UserId = userId,
                    FullName = "Test Employer",
                    Email = "employer@test.com"
                }
            };
        }

        private static Organization BuildOrganization(int id = 1, string status = "Approved")
        {
            return new Organization
            {
                OrganizationId = id,
                Name = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.example",
                VerificationStatus = status
            };
        }

        [Test]
        public async Task GetProfileAsync_ProfileExists_ReturnsDto()
        {
            var profile = CreateProfile();
            _repoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(profile);

            var result = await _service.GetProfileAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.CompanyName, Is.EqualTo("TestCorp"));
            Assert.That(result.FullName, Is.EqualTo("Test Employer"));
        }

        [Test]
        public void GetProfileAsync_ProfileNotFound_ThrowsException()
        {
            _repoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync((EmployerProfile?)null);

            var ex = Assert.ThrowsAsync<NotFoundException>(async () => await _service.GetProfileAsync(1));
            Assert.That(ex!.Message, Is.EqualTo("Profile not found."));
        }

        [Test]
        public async Task UpdateProfileAsync_ValidData_UpdatesAndReturnsDto()
        {
            var profile = CreateProfile();
            _repoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(profile);

            var dto = new UpdateEmployerProfileDto
            {
                CompanyName = "UpdatedCorp",
                Industry = "Finance",
                Website = "https://updatedcorp.com",
                Location = "Bangalore",
                Description = "Updated description"
            };

            var result = await _service.UpdateProfileAsync(1, dto);

            Assert.That(result.CompanyName, Is.EqualTo("UpdatedCorp"));
            Assert.That(result.Location, Is.EqualTo("Bangalore"));
            _repoMock.Verify(r => r.UpdateProfileAsync(profile), Times.Once);
            _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public void UpdateProfileAsync_ProfileNotFound_ThrowsException()
        {
            _repoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync((EmployerProfile?)null);

            var dto = new UpdateEmployerProfileDto
            {
                CompanyName = "UpdatedCorp",
                Industry = "Finance",
                Website = "https://updatedcorp.com",
                Location = "Bangalore",
                Description = "Updated description"
            };

            var ex = Assert.ThrowsAsync<NotFoundException>(async () => await _service.UpdateProfileAsync(1, dto));
            Assert.That(ex!.Message, Is.EqualTo("Profile not found."));
        }

        [Test]
        public async Task UpdateProfileAsync_PreservesUserDetailsAfterUpdate()
        {
            var profile = CreateProfile();
            _repoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(profile);

            var dto = new UpdateEmployerProfileDto
            {
                CompanyName = "NewName",
                Industry = "IT",
                Website = "https://newname.com",
                Location = "Chennai",
                Description = "New description"
            };

            var result = await _service.UpdateProfileAsync(1, dto);

            // Confirm linked User info remains intact even after profile field updates
            Assert.That(result.Email, Is.EqualTo("employer@test.com"));
            Assert.That(result.FullName, Is.EqualTo("Test Employer"));
        }

        // ---- Enterprise Architecture Refactor, Phase 4 — CreateEmployerAsync ----

        [Test]
        public async Task CreateEmployerAsync_ValidData_CreatesUserAndProfileAndNotifies()
        {
            var organization = BuildOrganization(1);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _authRepoMock.Setup(r => r.GetUserByEmailAsync("new.employer@hexaware.example")).ReturnsAsync((User?)null);
            _authRepoMock.Setup(r => r.AddUserAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);
            _authRepoMock.Setup(r => r.AddEmployerProfileAsync(It.IsAny<EmployerProfile>())).Returns(Task.CompletedTask);
            _authRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var dto = new CreateEmployerDto
            {
                FullName = "New Employer",
                Email = "new.employer@hexaware.example",
                Password = "Passw0rd!",
                Designation = "Recruiter"
            };

            var result = await _service.CreateEmployerAsync(1, dto);

            Assert.That(result.FullName, Is.EqualTo("New Employer"));
            Assert.That(result.Status, Is.EqualTo("Active"));
            _authRepoMock.Verify(r => r.AddUserAsync(It.Is<User>(u => u.Email == "new.employer@hexaware.example" && u.Role == "Employer")), Times.Once);
            _authRepoMock.Verify(r => r.AddEmployerProfileAsync(It.IsAny<EmployerProfile>()), Times.Once);
            _authRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
            _notificationServiceMock.Verify(n => n.CreateNotificationAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void CreateEmployerAsync_DuplicateEmail_ThrowsDuplicateException()
        {
            var organization = BuildOrganization(1);
            var existingUser = new User { UserId = 5, Email = "existing@hexaware.example", FullName = "Existing", PasswordHash = "hash", Role = "JobSeeker" };

            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _authRepoMock.Setup(r => r.GetUserByEmailAsync("existing@hexaware.example")).ReturnsAsync(existingUser);

            var dto = new CreateEmployerDto { FullName = "Dup", Email = "existing@hexaware.example", Password = "Passw0rd!" };

            Assert.ThrowsAsync<DuplicateException>(async () => await _service.CreateEmployerAsync(1, dto));
            _authRepoMock.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public void CreateEmployerAsync_OrganizationNotApproved_ThrowsValidationException()
        {
            var organization = BuildOrganization(1, "Pending");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);

            var dto = new CreateEmployerDto { FullName = "New Employer", Email = "new@hexaware.example", Password = "Passw0rd!" };

            Assert.ThrowsAsync<ValidationException>(async () => await _service.CreateEmployerAsync(1, dto));
            _authRepoMock.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public void CreateEmployerAsync_DepartmentBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var organization = BuildOrganization(1);
            var departmentInOtherOrg = new Department { DepartmentId = 9, OrganizationId = 2, Name = "Engineering" };

            _organizationRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(organization);
            _authRepoMock.Setup(r => r.GetUserByEmailAsync("new@hexaware.example")).ReturnsAsync((User?)null);
            _departmentRepoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(departmentInOtherOrg);

            var dto = new CreateEmployerDto { FullName = "New Employer", Email = "new@hexaware.example", Password = "Passw0rd!", DepartmentId = 9 };

            Assert.ThrowsAsync<NotFoundException>(async () => await _service.CreateEmployerAsync(1, dto));
            _authRepoMock.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
        }

        // ---- Enterprise Architecture Refactor, Phase 4 — Disable/EnableEmployerAsync ----

        [Test]
        public async Task DisableEmployerAsync_ActiveEmployer_SetsDisabled()
        {
            var profile = CreateProfile(status: "Active");
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);
            _repoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.DisableEmployerAsync(1, 1);

            Assert.That(result.Status, Is.EqualTo("Disabled"));
        }

        [Test]
        public void DisableEmployerAsync_AlreadyDisabled_ThrowsValidationException()
        {
            var profile = CreateProfile(status: "Disabled");
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);

            Assert.ThrowsAsync<ValidationException>(async () => await _service.DisableEmployerAsync(1, 1));
        }

        [Test]
        public void DisableEmployerAsync_EmployerBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var profile = CreateProfile(organizationId: 2);
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);

            Assert.ThrowsAsync<NotFoundException>(async () => await _service.DisableEmployerAsync(1, 1));
        }

        [Test]
        public async Task EnableEmployerAsync_DisabledEmployer_SetsActive()
        {
            var profile = CreateProfile(status: "Disabled");
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);
            _repoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _service.EnableEmployerAsync(1, 1);

            Assert.That(result.Status, Is.EqualTo("Active"));
        }

        [Test]
        public void EnableEmployerAsync_NotCurrentlyDisabled_ThrowsValidationException()
        {
            var profile = CreateProfile(status: "Active");
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);

            Assert.ThrowsAsync<ValidationException>(async () => await _service.EnableEmployerAsync(1, 1));
        }

        [Test]
        public void EnableEmployerAsync_EmployerBelongsToDifferentOrganization_ThrowsNotFoundException()
        {
            var profile = CreateProfile(organizationId: 2, status: "Disabled");
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(profile);

            Assert.ThrowsAsync<NotFoundException>(async () => await _service.EnableEmployerAsync(1, 1));
        }
    }
}
