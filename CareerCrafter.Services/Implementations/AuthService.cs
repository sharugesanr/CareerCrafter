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
            var existingUser = await _authRepository.GetUserByEmailAsync(dto.Email);
            if (existingUser != null)
                throw new DuplicateException("Email already registered.");

            if (dto.Role != "JobSeeker" && dto.Role != "Employer")
                throw new ValidationException("Invalid role. Must be JobSeeker or Employer.");

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = dto.Role,
                CreatedAt = DateTime.Now
            };

            await _authRepository.AddUserAsync(user);

            // Set the navigation property (not UserId) — user.UserId is still 0 here because
            // AddUserAsync no longer saves immediately. EF Core's change tracker resolves the
            // foreign key correctly from the User/Profile relationship once SaveChangesAsync
            // below commits both rows together in a single insert.
            if (dto.Role == "Employer")
            {
                await _authRepository.AddEmployerProfileAsync(new EmployerProfile
                {
                    User = user,
                    CompanyName = dto.CompanyName ?? "Not Specified"
                });
            }
            else
            {
                await _authRepository.AddJobSeekerProfileAsync(new JobSeekerProfile
                {
                    User = user
                });
            }

            // Single SaveChanges: User + profile commit together, so registration is atomic.
            await _authRepository.SaveChangesAsync();
            try
            {
                await _emailService.SendEmailAsync(
                    user.Email,
                    "Welcome to CareerCrafter!",
                    $"Hi {user.FullName},\n\nYour CareerCrafter account has been created successfully as a {user.Role}.\n\nStart exploring opportunities today!\n\n- CareerCrafter Team");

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

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _authRepository.GetUserByEmailAsync(dto.Email);

            if (user == null)
                throw new ValidationException("Invalid email or password.");

            var isValidPassword = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

            if (!isValidPassword)
                throw new ValidationException("Invalid email or password.");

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

        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"]!;
            var issuer = jwtSettings["Issuer"]!;
            var audience = jwtSettings["Audience"]!;
            var expiryInMinutes = int.Parse(jwtSettings["ExpiryInMinutes"]!);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.Name, user.FullName)
            };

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


   