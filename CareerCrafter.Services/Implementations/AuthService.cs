using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notificationService;

        public AuthService(
            IAuthRepository authRepository,
            IConfiguration configuration,
            IEmailService emailService,
            INotificationService notificationService)
        {
            _authRepository = authRepository;
            _configuration = configuration;
            _emailService = emailService;
            _notificationService = notificationService;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            // Public self-registration is Job-Seeker-only as of the Enterprise Architecture
            // Refactor — there is no "Role" choice anymore. Employers are created exclusively by
            // an Organization Admin; organizations register via RegisterOrganizationAsync below.
            var existingUser = await _authRepository.GetUserByEmailAsync(dto.Email);
            if (existingUser != null)
                throw new DuplicateException("Email already registered.");

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = "JobSeeker",
                CreatedAt = DateTime.Now
            };

            await _authRepository.AddUserAsync(user);

            // Set the navigation property (not UserId) — user.UserId is still 0 here because
            // AddUserAsync no longer saves immediately. EF Core's change tracker resolves the
            // foreign key correctly from the User/Profile relationship once SaveChangesAsync
            // below commits both rows together in a single insert.
            await _authRepository.AddJobSeekerProfileAsync(new JobSeekerProfile
            {
                User = user
            });

            // Single SaveChanges: User + profile commit together, so registration is atomic.
            await _authRepository.SaveChangesAsync();
            try
            {
                await _emailService.SendEmailAsync(
                    user.Email,
                    "Welcome to CareerCrafter!",
                    $"Hi {user.FullName},\n\nYour CareerCrafter account has been created successfully.\n\nStart exploring opportunities today!\n\n- CareerCrafter Team");

                await _notificationService.CreateNotificationAsync(user.UserId, "Welcome to CareerCrafter! Your account has been created successfully.");
            }
            catch (Exception)
            {
                // Email/notification failure should not break registration
            }
            var token = GenerateJwtToken(user);

            return new AuthResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                UserId = user.UserId
            };
        }

        public async Task<AuthResponseDto> RegisterOrganizationAsync(RegisterOrganizationDto dto)
        {
            // This is the ONLY way a company joins the platform — there is no public Employer
            // registration. The submitter becomes this Organization's Organization Admin
            // immediately, but every organization-scoped capability (creating Employers, posting
            // jobs, managing employees, analytics, Internal Mobility) stays gated behind
            // Organization.VerificationStatus == "Approved" until a Platform Admin reviews it.
            var existingUser = await _authRepository.GetUserByEmailAsync(dto.AdminEmail);
            if (existingUser != null)
                throw new DuplicateException("Email already registered.");

            var existingOrganization = await _authRepository.GetOrganizationByOfficialEmailAsync(dto.OfficialEmail);
            if (existingOrganization != null)
                throw new DuplicateException("An organization with this official email is already registered.");

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.AdminPassword);

            var user = new User
            {
                FullName = dto.AdminFullName,
                Email = dto.AdminEmail,
                PasswordHash = passwordHash,
                Role = "OrganizationAdmin",
                CreatedAt = DateTime.Now
            };
            await _authRepository.AddUserAsync(user);

            var organization = new Organization
            {
                Name = dto.OrganizationName,
                Website = dto.Website,
                OfficialEmail = dto.OfficialEmail,
                Description = dto.Description,
                VerificationStatus = "Pending",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            await _authRepository.AddOrganizationAsync(organization);

            // Navigation properties again (not the still-zero UserId/OrganizationId) — resolved
            // by EF Core's change tracker when every row above commits together below.
            await _authRepository.AddOrganizationAdminProfileAsync(new OrganizationAdminProfile
            {
                User = user,
                Organization = organization,
                CreatedAt = DateTime.Now
            });

            // Single SaveChanges: User + Organization + OrganizationAdminProfile commit together,
            // so an organization registration can never be left half-created.
            await _authRepository.SaveChangesAsync();

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email,
                    "CareerCrafter — Organization Registration Received",
                    $"Hi {user.FullName},\n\nThank you for registering {organization.Name} on CareerCrafter.\n\n" +
                    "Your organization is now awaiting verification by a Platform Admin. Once approved, " +
                    "you'll be able to create Employer accounts, post jobs, and manage your organization.\n\n" +
                    "- CareerCrafter Team");

                await _notificationService.CreateNotificationAsync(
                    user.UserId,
                    $"Your organization '{organization.Name}' has been submitted and is awaiting Platform Admin verification.");
            }
            catch (Exception)
            {
                // Email/notification failure should not break registration
            }

            var token = GenerateJwtToken(user, organization.OrganizationId);

            return new AuthResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                UserId = user.UserId,
                OrganizationId = organization.OrganizationId,
                OrganizationVerificationStatus = organization.VerificationStatus
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _authRepository.GetUserByEmailAsync(dto.Email);

            if (user == null)
                throw new ValidationException("Invalid email or password.");

            var isValidPassword = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

            if (!isValidPassword)
                throw new ValidationException("Invalid email or password.");

            // Employers and Organization Admins carry an OrganizationId — resolved here so it can
            // be embedded as a JWT claim (see GenerateJwtToken) and surfaced on the login response,
            // which is what lets the frontend route an unapproved organization straight to the
            // pending-verification page without a second round-trip.
            Organization? organization = user.Role switch
            {
                "Employer" => await _authRepository.GetOrganizationForEmployerAsync(user.UserId),
                "OrganizationAdmin" => await _authRepository.GetOrganizationForOrganizationAdminAsync(user.UserId),
                _ => null
            };

            var token = GenerateJwtToken(user, organization?.OrganizationId);

            return new AuthResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                UserId = user.UserId,
                OrganizationId = organization?.OrganizationId,
                OrganizationVerificationStatus = organization?.VerificationStatus
            };
        }

        public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            var user = await _authRepository.GetUserByEmailAsync(dto.Email);

            if (user == null)
                throw new ValidationException("No account found with this email.");

            await _authRepository.InvalidatePreviousOtpsAsync(user.UserId);

            var otp = GenerateOtp();

            var passwordResetOtp = new PasswordResetOtp
            {
                UserId = user.UserId,
                OtpCode = otp,
                CreatedAt = DateTime.Now,
                ExpiresAt = DateTime.Now.AddMinutes(10),
                IsUsed = false
            };

            
            await _authRepository.AddPasswordResetOtpAsync(passwordResetOtp);
            await _authRepository.SaveChangesAsync();

            await _emailService.SendEmailAsync(
                user.Email,
                "CareerCrafter Password Reset OTP",
        $@"Hello {user.FullName},

Your OTP for resetting your CareerCrafter password is:

{otp}

This OTP is valid for 10 minutes.

If you did not request a password reset, please ignore this email.

Regards,
CareerCrafter Team");
        }


        public async Task ResetPasswordAsync(ResetPasswordDto dto)
        {
            var user = await _authRepository.GetUserByEmailAsync(dto.Email);

            if (user == null)
                throw new ValidationException("No account found with this email.");

            var otpRecord = await _authRepository.GetLatestOtpAsync(user.UserId, dto.OtpCode);

            if (otpRecord == null)
                throw new ValidationException("Invalid or expired OTP.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

            otpRecord.IsUsed = true;

            await _authRepository.UpdateUserAsync(user);

            await _authRepository.SaveChangesAsync();
        }

        /// <summary>
        /// <paramref name="organizationId"/> is only passed for Employer/OrganizationAdmin
        /// callers (see LoginAsync/RegisterOrganizationAsync) — it becomes a custom "OrganizationId"
        /// claim so controllers can read the caller's organization straight off the token (see
        /// CareerCrafter.API.Extensions.ClaimsPrincipalExtensions) instead of re-querying it.
        /// </summary>
        private string GenerateJwtToken(User user, int? organizationId = null)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"]!;
            var issuer = jwtSettings["Issuer"]!;
            var audience = jwtSettings["Audience"]!;
            var expiryInMinutes = int.Parse(jwtSettings["ExpiryInMinutes"]!);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.Name, user.FullName)
            };

            if (organizationId.HasValue)
            {
                claims.Add(new Claim("OrganizationId", organizationId.Value.ToString()));
            }

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.Now.AddMinutes(expiryInMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateOtp()
        {
            return RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();
        }
    }
}


   