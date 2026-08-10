using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Common;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class EmployerService : IEmployerService
    {
        private readonly IEmployerRepository _repository;
        private readonly IAuthRepository _authRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;
        private readonly ILogger<EmployerService> _logger;

        public EmployerService(
            IEmployerRepository repository,
            IAuthRepository authRepository,
            IOrganizationRepository organizationRepository,
            IDepartmentRepository departmentRepository,
            INotificationService notificationService,
            IEmailService emailService,
            ILogger<EmployerService> logger)
        {
            _repository = repository;
            _authRepository = authRepository;
            _organizationRepository = organizationRepository;
            _departmentRepository = departmentRepository;
            _notificationService = notificationService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<EmployerProfileDto> GetProfileAsync(int userId)
        {
            var profile = await _repository.GetByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Profile not found.");

            return MapToProfileDto(profile);
        }

        public async Task<EmployerProfileDto> UpdateProfileAsync(int userId, UpdateEmployerProfileDto dto)
        {
            var profile = await _repository.GetByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Profile not found.");

            profile.CompanyName = dto.CompanyName;
            profile.Industry = dto.Industry;
            profile.Website = dto.Website;
            profile.Location = dto.Location;
            profile.Description = dto.Description;

            await _repository.UpdateProfileAsync(profile);
            await _repository.SaveChangesAsync();

            return MapToProfileDto(profile);
        }

        /// <summary>
        /// Organization Admin creates a new Employer account for their own organization — the
        /// only way an Employer account comes into being (Enterprise Architecture Refactor,
        /// Phase 1). Mirrors the atomic User+Profile creation pattern already established in
        /// AuthService.RegisterOrganizationAsync: navigation properties are set on the new rows
        /// (not FK id properties, which are still 0 here) and everything commits together in a
        /// single SaveChangesAsync so a failure can never leave an orphaned User with no profile.
        /// </summary>
        public async Task<EmployerSummaryDto> CreateEmployerAsync(int organizationId, CreateEmployerDto dto)
        {
            var organization = await GetApprovedOrganizationOrThrowAsync(organizationId);

            var existingUser = await _authRepository.GetUserByEmailAsync(dto.Email);
            if (existingUser != null)
                throw new DuplicateException("Email already registered.");

            Department? department = null;
            if (dto.DepartmentId.HasValue)
                department = await GetDepartmentInOrganizationOrThrowAsync(organizationId, dto.DepartmentId.Value);

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = "Employer",
                CreatedAt = DateTime.Now
            };
            await _authRepository.AddUserAsync(user);

            var profile = new EmployerProfile
            {
                User = user,
                Organization = organization,
                AssignedDepartment = department,
                Designation = dto.Designation,
                Status = "Active",
                // Legacy required field, superseded by Organization.Name — kept populated so any
                // call site that hasn't migrated off it yet still sees a sensible value.
                CompanyName = organization.Name
            };
            await _authRepository.AddEmployerProfileAsync(profile);

            // Single SaveChanges: User + EmployerProfile commit together, so this can never leave
            // an orphaned User row with no profile.
            await _authRepository.SaveChangesAsync();

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email,
                    "TalentSphere AI — Employer Account Created",
                    $"Hi {user.FullName},\n\nAn Employer account has been created for you under '{organization.Name}' on TalentSphere AI.\n\n" +
                    "You can sign in with this email address and the password you were given to start posting jobs and managing applicants.\n\n" +
                    "- TalentSphere AI Team");

                await _notificationService.CreateNotificationAsync(
                    user.UserId,
                    $"Your Employer account under '{organization.Name}' has been created.");
            }
            catch (Exception ex)
            {
                // Email/notification failure must never mask the account creation that already committed above.
                _logger.LogWarning(ex, "Failed to notify newly created Employer {UserId}.", user.UserId);
            }

            _logger.LogInformation(
                "Organization {OrganizationId} created Employer {EmployerProfileId}.",
                organizationId, profile.EmployerProfileId);

            return MapToSummaryDto(profile);
        }

        public async Task<List<EmployerSummaryDto>> GetByOrganizationAsync(int organizationId)
        {
            var employers = await _repository.GetByOrganizationIdAsync(organizationId);
            return employers.Select(MapToSummaryDto).ToList();
        }

        public async Task<EmployerSummaryDto> DisableEmployerAsync(int organizationId, int employerProfileId)
        {
            var profile = await GetEmployerInOrganizationOrThrowAsync(organizationId, employerProfileId);

            if (string.Equals(profile.Status, "Disabled", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException($"Employer {employerProfileId} is already disabled.");

            profile.Status = "Disabled";
            await _repository.UpdateProfileAsync(profile);
            await _repository.SaveChangesAsync();

            _logger.LogInformation(
                "Organization {OrganizationId} disabled Employer {EmployerProfileId}.",
                organizationId, employerProfileId);

            return MapToSummaryDto(profile);
        }

        /// <summary>
        /// Re-enables a previously disabled Employer. Not part of the original "create/disable"
        /// spec — added for the same reason ReactivateAsync was added to OrganizationService in
        /// Phase 3: a disable action with no way back is a dead end. Flagged in the Phase 4 report.
        /// </summary>
        public async Task<EmployerSummaryDto> EnableEmployerAsync(int organizationId, int employerProfileId)
        {
            var profile = await GetEmployerInOrganizationOrThrowAsync(organizationId, employerProfileId);

            if (!string.Equals(profile.Status, "Disabled", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException($"Employer {employerProfileId} is not currently disabled.");

            profile.Status = "Active";
            await _repository.UpdateProfileAsync(profile);
            await _repository.SaveChangesAsync();

            _logger.LogInformation(
                "Organization {OrganizationId} re-enabled Employer {EmployerProfileId}.",
                organizationId, employerProfileId);

            return MapToSummaryDto(profile);
        }

        private async Task<Organization> GetApprovedOrganizationOrThrowAsync(int organizationId)
        {
            var organization = await _organizationRepository.GetByIdAsync(organizationId)
                ?? throw new NotFoundException($"Organization {organizationId} was not found.");

            OrganizationAccessGuard.EnsureApproved(organization);
            return organization;
        }

        private async Task<Department> GetDepartmentInOrganizationOrThrowAsync(int organizationId, int departmentId)
        {
            var department = await _departmentRepository.GetByIdAsync(departmentId)
                ?? throw new NotFoundException($"Department {departmentId} was not found.");

            if (department.OrganizationId != organizationId)
                throw new NotFoundException($"Department {departmentId} was not found.");

            return department;
        }

        /// <summary>
        /// Fetches an EmployerProfile and verifies it belongs to <paramref name="organizationId"/>
        /// — every Organization-Admin-facing action must check this so one organization's admin
        /// can never read or mutate another organization's Employer by guessing an id.
        /// </summary>
        private async Task<EmployerProfile> GetEmployerInOrganizationOrThrowAsync(int organizationId, int employerProfileId)
        {
            var profile = await _repository.GetByIdAsync(employerProfileId)
                ?? throw new NotFoundException($"Employer {employerProfileId} was not found.");

            if (profile.OrganizationId != organizationId)
                throw new NotFoundException($"Employer {employerProfileId} was not found.");

            return profile;
        }

        private static EmployerProfileDto MapToProfileDto(EmployerProfile profile) => new()
        {
            EmployerProfileId = profile.EmployerProfileId,
            CompanyName = profile.CompanyName,
            Industry = profile.Industry,
            Website = profile.Website,
            Location = profile.Location,
            Description = profile.Description,
            FullName = profile.User.FullName,
            Email = profile.User.Email,
            Status = profile.Status
        };

        private static EmployerSummaryDto MapToSummaryDto(EmployerProfile profile) => new()
        {
            EmployerProfileId = profile.EmployerProfileId,
            FullName = profile.User.FullName,
            Email = profile.User.Email,
            DepartmentId = profile.DepartmentId,
            DepartmentName = profile.AssignedDepartment?.Name,
            Designation = profile.Designation,
            Status = profile.Status,
            ActiveJobCount = profile.JobListings?.Count(j => j.IsActive == true) ?? 0
        };
    }
}
