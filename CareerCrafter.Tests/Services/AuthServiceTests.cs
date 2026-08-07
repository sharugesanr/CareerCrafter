using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Configuration;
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
    public class AuthServiceTests
    {
        private Mock<IAuthRepository> _authRepoMock = null!;
        private Mock<IEmailService> _emailServiceMock = null!;
        private Mock<INotificationService> _notificationServiceMock = null!;
        private IConfiguration _configuration = null!;
        private AuthService _authService = null!;

        [SetUp]
        public void SetUp()
        {
            _authRepoMock = new Mock<IAuthRepository>();
            _emailServiceMock = new Mock<IEmailService>();
            _notificationServiceMock = new Mock<INotificationService>();

            var inMemorySettings = new Dictionary<string, string?>
            {
                { "JwtSettings:SecretKey", "TestSecretKeyForUnitTesting1234567890" },
                { "JwtSettings:Issuer", "CareerCrafter" },
                { "JwtSettings:Audience", "CareerCrafterUsers" },
                { "JwtSettings:ExpiryInMinutes", "60" }
            };

            _configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            _emailServiceMock
                .Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            _notificationServiceMock
                .Setup(n => n.CreateNotificationAsync(It.IsAny<int>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            _authService = new AuthService(
                _authRepoMock.Object,
                _configuration,
                _emailServiceMock.Object,
                _notificationServiceMock.Object);
        }

        [Test]
        public async Task RegisterAsync_ValidJobSeeker_ReturnsAuthResponseWithToken()
        {
            var dto = new RegisterDto
            {
                FullName = "Test Seeker",
                Email = "seeker@test.com",
                Password = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync((User?)null);

            _authRepoMock.Setup(r => r.AddUserAsync(It.IsAny<User>()))
                .ReturnsAsync((User u) => { u.UserId = 1; return u; });

            var result = await _authService.RegisterAsync(dto);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Token, Is.Not.Null.And.Not.Empty);
            Assert.That(result.Role, Is.EqualTo("JobSeeker"));
            Assert.That(result.OrganizationId, Is.Null);
            _authRepoMock.Verify(r => r.AddJobSeekerProfileAsync(It.IsAny<JobSeekerProfile>()), Times.Once);
            _authRepoMock.Verify(r => r.AddEmployerProfileAsync(It.IsAny<EmployerProfile>()), Times.Never);
        }

        [Test]
        public void RegisterAsync_DuplicateEmail_ThrowsException()
        {
            var dto = new RegisterDto
            {
                FullName = "Test Seeker",
                Email = "existing@test.com",
                Password = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(new User { UserId = 1, Email = dto.Email });

            var ex = Assert.ThrowsAsync<DuplicateException>(async () => await _authService.RegisterAsync(dto));
            Assert.That(ex!.Message, Is.EqualTo("Email already registered."));
        }

        [Test]
        public async Task RegisterOrganizationAsync_Valid_ReturnsPendingAuthResponseWithToken()
        {
            var dto = new RegisterOrganizationDto
            {
                OrganizationName = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.test",
                AdminFullName = "Org Admin",
                AdminEmail = "orgadmin@hexaware.test",
                AdminPassword = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.AdminEmail))
                .ReturnsAsync((User?)null);

            _authRepoMock.Setup(r => r.GetOrganizationByOfficialEmailAsync(dto.OfficialEmail))
                .ReturnsAsync((Organization?)null);

            _authRepoMock.Setup(r => r.AddUserAsync(It.IsAny<User>()))
                .ReturnsAsync((User u) => { u.UserId = 10; return u; });

            _authRepoMock.Setup(r => r.AddOrganizationAsync(It.IsAny<Organization>()))
                .Callback((Organization o) => o.OrganizationId = 99)
                .Returns(Task.CompletedTask);

            var result = await _authService.RegisterOrganizationAsync(dto);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Token, Is.Not.Null.And.Not.Empty);
            Assert.That(result.Role, Is.EqualTo("OrganizationAdmin"));
            Assert.That(result.OrganizationId, Is.EqualTo(99));
            Assert.That(result.OrganizationVerificationStatus, Is.EqualTo("Pending"));
            _authRepoMock.Verify(r => r.AddOrganizationAdminProfileAsync(It.IsAny<OrganizationAdminProfile>()), Times.Once);
        }

        [Test]
        public void RegisterOrganizationAsync_DuplicateAdminEmail_ThrowsException()
        {
            var dto = new RegisterOrganizationDto
            {
                OrganizationName = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.test",
                AdminFullName = "Org Admin",
                AdminEmail = "existing@test.com",
                AdminPassword = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.AdminEmail))
                .ReturnsAsync(new User { UserId = 1, Email = dto.AdminEmail });

            var ex = Assert.ThrowsAsync<DuplicateException>(
                async () => await _authService.RegisterOrganizationAsync(dto));
            Assert.That(ex!.Message, Is.EqualTo("Email already registered."));
        }

        [Test]
        public void RegisterOrganizationAsync_DuplicateOrganizationEmail_ThrowsException()
        {
            var dto = new RegisterOrganizationDto
            {
                OrganizationName = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.test",
                AdminFullName = "Org Admin",
                AdminEmail = "orgadmin@hexaware.test",
                AdminPassword = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.AdminEmail))
                .ReturnsAsync((User?)null);

            _authRepoMock.Setup(r => r.GetOrganizationByOfficialEmailAsync(dto.OfficialEmail))
                .ReturnsAsync(new Organization { OrganizationId = 1, OfficialEmail = dto.OfficialEmail });

            var ex = Assert.ThrowsAsync<DuplicateException>(
                async () => await _authService.RegisterOrganizationAsync(dto));
            Assert.That(ex!.Message, Is.EqualTo("An organization with this official email is already registered."));
        }

        [Test]
        public async Task LoginAsync_ValidCredentials_ReturnsAuthResponseWithToken()
        {
            var dto = new LoginDto
            {
                Email = "seeker@test.com",
                Password = "Test@123"
            };

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var existingUser = new User
            {
                UserId = 1,
                FullName = "Test Seeker",
                Email = dto.Email,
                PasswordHash = hashedPassword,
                Role = "JobSeeker"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(existingUser);

            var result = await _authService.LoginAsync(dto);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Token, Is.Not.Null.And.Not.Empty);
            Assert.That(result.Email, Is.EqualTo(dto.Email));
            Assert.That(result.OrganizationId, Is.Null);
        }

        [Test]
        public async Task LoginAsync_Employer_ReturnsOrganizationContext()
        {
            var dto = new LoginDto
            {
                Email = "employer@test.com",
                Password = "Test@123"
            };

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var existingUser = new User
            {
                UserId = 5,
                FullName = "Test Employer",
                Email = dto.Email,
                PasswordHash = hashedPassword,
                Role = "Employer"
            };

            var organization = new Organization
            {
                OrganizationId = 42,
                Name = "Hexaware Technologies",
                OfficialEmail = "hr@hexaware.test",
                VerificationStatus = "Approved"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(existingUser);

            _authRepoMock.Setup(r => r.GetOrganizationForEmployerAsync(existingUser.UserId))
                .ReturnsAsync(organization);

            var result = await _authService.LoginAsync(dto);

            Assert.That(result.OrganizationId, Is.EqualTo(42));
            Assert.That(result.OrganizationVerificationStatus, Is.EqualTo("Approved"));
        }

        [Test]
        public void LoginAsync_WrongPassword_ThrowsException()
        {
            var dto = new LoginDto
            {
                Email = "seeker@test.com",
                Password = "WrongPassword"
            };

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Test@123");

            var existingUser = new User
            {
                UserId = 1,
                FullName = "Test Seeker",
                Email = dto.Email,
                PasswordHash = hashedPassword,
                Role = "JobSeeker"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(existingUser);

            var ex = Assert.ThrowsAsync<ValidationException>(async () => await _authService.LoginAsync(dto));
            Assert.That(ex!.Message, Is.EqualTo("Invalid email or password."));
        }

        [Test]
        public void LoginAsync_UserNotFound_ThrowsException()
        {
            var dto = new LoginDto
            {
                Email = "doesnotexist@test.com",
                Password = "Test@123"
            };

            _authRepoMock.Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync((User?)null);

            var ex = Assert.ThrowsAsync<ValidationException>(async () => await _authService.LoginAsync(dto));
            Assert.That(ex!.Message, Is.EqualTo("Invalid email or password."));
        }

        [Test]
        public async Task ForgotPasswordAsync_ValidEmail_SendsOtpSuccessfully()
        {
            var dto = new ForgotPasswordDto
            {
                Email = "seeker@test.com"
            };

            var user = new User
            {
                UserId = 1,
                FullName = "Test Seeker",
                Email = dto.Email
            };

            _authRepoMock
                .Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(user);

            _authRepoMock
                .Setup(r => r.InvalidatePreviousOtpsAsync(user.UserId))
                .Returns(Task.CompletedTask);

            _authRepoMock
                .Setup(r => r.AddPasswordResetOtpAsync(It.IsAny<PasswordResetOtp>()))
                .Returns(Task.CompletedTask);

            _authRepoMock
                .Setup(r => r.SaveChangesAsync())
                .Returns(Task.CompletedTask);

            await _authService.ForgotPasswordAsync(dto);

            _authRepoMock.Verify(r => r.InvalidatePreviousOtpsAsync(user.UserId), Times.Once);

            _authRepoMock.Verify(r => r.AddPasswordResetOtpAsync(It.IsAny<PasswordResetOtp>()), Times.Once);

            _authRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);

            _emailServiceMock.Verify(e =>
                e.SendEmailAsync(
                    dto.Email,
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Once);
        }

        [Test]
        public void ForgotPasswordAsync_UserNotFound_ThrowsValidationException()
        {
            var dto = new ForgotPasswordDto
            {
                Email = "unknown@test.com"
            };

            _authRepoMock
                .Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync((User?)null);

            var ex = Assert.ThrowsAsync<ValidationException>(
                async () => await _authService.ForgotPasswordAsync(dto));

            Assert.That(ex!.Message,
                Is.EqualTo("No account found with this email."));
        }

        [Test]
        public async Task ForgotPasswordAsync_InvalidatesPreviousOtps_BeforeCreatingNewOtp()
        {
            var dto = new ForgotPasswordDto
            {
                Email = "seeker@test.com"
            };

            var user = new User
            {
                UserId = 1,
                Email = dto.Email,
                FullName = "Test Seeker"
            };

            var sequence = new MockSequence();

            _authRepoMock
                .InSequence(sequence)
                .Setup(r => r.InvalidatePreviousOtpsAsync(user.UserId))
                .Returns(Task.CompletedTask);

            _authRepoMock
                .InSequence(sequence)
                .Setup(r => r.AddPasswordResetOtpAsync(It.IsAny<PasswordResetOtp>()))
                .Returns(Task.CompletedTask);

            _authRepoMock
                .Setup(r => r.GetUserByEmailAsync(dto.Email))
                .ReturnsAsync(user);

            _authRepoMock
                .Setup(r => r.SaveChangesAsync())
                .Returns(Task.CompletedTask);

            await _authService.ForgotPasswordAsync(dto);

            _authRepoMock.Verify(r => r.InvalidatePreviousOtpsAsync(user.UserId), Times.Once);

            _authRepoMock.Verify(r => r.AddPasswordResetOtpAsync(It.IsAny<PasswordResetOtp>()), Times.Once);
        }
    }
}
