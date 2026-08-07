using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace CareerCrafter.Tests.Services
{
    [TestFixture]
    public class DepartmentServiceTests
    {
        private Mock<IDepartmentRepository> _departmentRepoMock = null!;
        private Mock<IOrganizationRepository> _organizationRepoMock = null!;
        private Mock<ILogger<DepartmentService>> _loggerMock = null!;
        private DepartmentService _departmentService = null!;

        [SetUp]
        public void SetUp()
        {
            _departmentRepoMock = new Mock<IDepartmentRepository>();
            _organizationRepoMock = new Mock<IOrganizationRepository>();
            _loggerMock = new Mock<ILogger<DepartmentService>>();

            _departmentService = new DepartmentService(
                _departmentRepoMock.Object,
                _organizationRepoMock.Object,
                _loggerMock.Object);
        }

        private static Organization BuildOrganization(int id, string status = "Approved")
        {
            return new Organization
            {
                OrganizationId = id,
                Name = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.example",
                VerificationStatus = status
            };
        }

        private static Department BuildDepartment(int id, int organizationId, string name, int employerCount = 0, int employeeCount = 0)
        {
            var department = new Department
            {
                DepartmentId = id,
                OrganizationId = organizationId,
                Name = name,
                CreatedAt = DateTime.Now
            };

            for (var i = 0; i < employerCount; i++)
                department.EmployerProfiles.Add(new EmployerProfile { EmployerProfileId = i + 1, OrganizationId = organizationId });

            for (var i = 0; i < employeeCount; i++)
                department.EmployeeOrganizations.Add(new EmployeeOrganization { EmployeeOrganizationId = i + 1, OrganizationId = organizationId });

            return department;
        }

        [Test]
        public async Task GetByOrganizationAsync_ReturnsDtosWithCorrectCounts()
        {
            var departments = new List<Department>
            {
                BuildDepartment(1, 10, "Engineering", employerCount: 2, employeeCount: 3),
                BuildDepartment(2, 10, "Talent Acquisition")
            };

            _departmentRepoMock.Setup(r => r.GetByOrganizationIdAsync(10)).ReturnsAsync(departments);

            var result = await _departmentService.GetByOrganizationAsync(10);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].EmployerCount, Is.EqualTo(2));
            Assert.That(result[0].EmployeeCount, Is.EqualTo(3));
            Assert.That(result[1].EmployerCount, Is.EqualTo(0));
        }

        [Test]
        public async Task CreateAsync_ValidData_CreatesAndReturnsDto()
        {
            var organization = BuildOrganization(10);
            _organizationRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(organization);
            _departmentRepoMock.Setup(r => r.GetByNameAsync(10, "Engineering")).ReturnsAsync((Department?)null);
            _departmentRepoMock.Setup(r => r.AddAsync(It.IsAny<Department>())).Returns(Task.CompletedTask);
            _departmentRepoMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

            var result = await _departmentService.CreateAsync(10, new CreateDepartmentDto { Name = "Engineering" });

            Assert.That(result.Name, Is.EqualTo("Engineering"));
            _departmentRepoMock.Verify(r => r.AddAsync(It.Is<Department>(d => d.OrganizationId == 10 && d.Name == "Engineering")), Times.Once);
            _departmentRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public void CreateAsync_UnknownOrganization_ThrowsNotFoundException()
        {
            _organizationRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Organization?)null);

            Assert.ThrowsAsync<NotFoundException>(async () =>
                await _departmentService.CreateAsync(99, new CreateDepartmentDto { Name = "Engineering" }));
        }

        [Test]
        public void CreateAsync_OrganizationNotApproved_ThrowsValidationException()
        {
            var organization = BuildOrganization(10, "Pending");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(organization);

            Assert.ThrowsAsync<ValidationException>(async () =>
                await _departmentService.CreateAsync(10, new CreateDepartmentDto { Name = "Engineering" }));

            _departmentRepoMock.Verify(r => r.AddAsync(It.IsAny<Department>()), Times.Never);
        }

        [Test]
        public void CreateAsync_DuplicateNameInSameOrganization_ThrowsDuplicateException()
        {
            var organization = BuildOrganization(10);
            var existing = BuildDepartment(1, 10, "Engineering");
            _organizationRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(organization);
            _departmentRepoMock.Setup(r => r.GetByNameAsync(10, "Engineering")).ReturnsAsync(existing);

            Assert.ThrowsAsync<DuplicateException>(async () =>
                await _departmentService.CreateAsync(10, new CreateDepartmentDto { Name = "Engineering" }));

            _departmentRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
        }
    }
}
