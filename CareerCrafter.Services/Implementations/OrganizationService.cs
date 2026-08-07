using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class OrganizationService : IOrganizationService
    {
        private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
        {
            "Pending", "Approved", "Rejected", "Suspended"
        };

        private readonly IOrganizationRepository _organizationRepository;
        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;
        private readonly ILogger<OrganizationService> _logger;

        public OrganizationService(
            IOrganizationRepository organizationRepository,
            INotificationService notificationService,
            IEmailService emailService,
            ILogger<OrganizationService> logger)
        {
            _organizationRepository = organizationRepository;
            _notificationService = notificationService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<List<OrganizationSummaryDto>> GetAllAsync(string? verificationStatus)
        {
            if (!string.IsNullOrWhiteSpace(verificationStatus) && !ValidStatuses.Contains(verificationStatus))
            {
                throw new ValidationException(
                    $"'{verificationStatus}' is not a valid organization status. Expected one of: Pending, Approved, Rejected, Suspended.");
            }

            var organizations = await _organizationRepository.GetAllAsync(verificationStatus);
            return organizations.Select(MapToSummaryDto).ToList();
        }

        public async Task<OrganizationDetailDto> GetByIdAsync(int organizationId)
        {
            var organization = await GetOrThrowAsync(organizationId);
            return MapToDetailDto(organization);
        }

        public async Task<OrganizationDetailDto> ApproveAsync(int organizationId)
        {
            var organization = await GetOrThrowAsync(organizationId);

            if (!string.Equals(organization.VerificationStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"Only Pending organizations can be approved. '{organization.Name}' is currently {organization.VerificationStatus}.");
            }

            organization.VerificationStatus = "Approved";
            organization.RejectionReason = null;
            organization.VerifiedAt = DateTime.UtcNow;
            organization.UpdatedAt = DateTime.UtcNow;

            await _organizationRepository.SaveChangesAsync();

            await NotifyOrganizationAdminAsync(
                organization,
                "Your organization has been approved",
                $"Good news — '{organization.Name}' has been approved on TalentSphere AI. " +
                "You can now sign in and start creating Employer accounts for your organization.");

            _logger.LogInformation("Organization {OrganizationId} approved.", organizationId);

            return MapToDetailDto(organization);
        }

        public async Task<OrganizationDetailDto> RejectAsync(int organizationId, RejectOrganizationDto dto)
        {
            var organization = await GetOrThrowAsync(organizationId);

            if (!string.Equals(organization.VerificationStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"Only Pending organizations can be rejected. '{organization.Name}' is currently {organization.VerificationStatus}.");
            }

            organization.VerificationStatus = "Rejected";
            organization.RejectionReason = dto.Reason;
            organization.VerifiedAt = DateTime.UtcNow;
            organization.UpdatedAt = DateTime.UtcNow;

            await _organizationRepository.SaveChangesAsync();

            await NotifyOrganizationAdminAsync(
                organization,
                "Your organization registration was rejected",
                $"Your registration for '{organization.Name}' on TalentSphere AI was not approved.\n\nReason: {dto.Reason}");

            _logger.LogInformation("Organization {OrganizationId} rejected.", organizationId);

            return MapToDetailDto(organization);
        }

        public async Task<OrganizationDetailDto> SuspendAsync(int organizationId, SuspendOrganizationDto dto)
        {
            var organization = await GetOrThrowAsync(organizationId);

            if (!string.Equals(organization.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"Only Approved organizations can be suspended. '{organization.Name}' is currently {organization.VerificationStatus}.");
            }

            organization.VerificationStatus = "Suspended";
            organization.RejectionReason = dto.Reason;
            organization.UpdatedAt = DateTime.UtcNow;

            await _organizationRepository.SaveChangesAsync();

            await NotifyOrganizationAdminAsync(
                organization,
                "Your organization has been suspended",
                $"'{organization.Name}' has been suspended on TalentSphere AI.\n\nReason: {dto.Reason}\n\n" +
                "Contact platform support if you believe this is in error.");

            _logger.LogInformation("Organization {OrganizationId} suspended.", organizationId);

            return MapToDetailDto(organization);
        }

        public async Task<OrganizationDetailDto> ReactivateAsync(int organizationId)
        {
            var organization = await GetOrThrowAsync(organizationId);

            if (!string.Equals(organization.VerificationStatus, "Suspended", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"Only Suspended organizations can be reactivated. '{organization.Name}' is currently {organization.VerificationStatus}.");
            }

            organization.VerificationStatus = "Approved";
            organization.RejectionReason = null;
            organization.VerifiedAt = DateTime.UtcNow;
            organization.UpdatedAt = DateTime.UtcNow;

            await _organizationRepository.SaveChangesAsync();

            await NotifyOrganizationAdminAsync(
                organization,
                "Your organization has been reactivated",
                $"'{organization.Name}' has been reactivated and is Approved again on TalentSphere AI.");

            _logger.LogInformation("Organization {OrganizationId} reactivated.", organizationId);

            return MapToDetailDto(organization);
        }

        public async Task<OrganizationAnalyticsDto> GetAnalyticsAsync()
        {
            var organizations = await _organizationRepository.GetAllAsync(null);
            var approved = organizations
                .Where(o => string.Equals(o.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase))
                .ToList();

            return new OrganizationAnalyticsDto
            {
                TotalOrganizations = organizations.Count,
                PendingCount = organizations.Count(o => string.Equals(o.VerificationStatus, "Pending", StringComparison.OrdinalIgnoreCase)),
                ApprovedCount = approved.Count,
                RejectedCount = organizations.Count(o => string.Equals(o.VerificationStatus, "Rejected", StringComparison.OrdinalIgnoreCase)),
                SuspendedCount = organizations.Count(o => string.Equals(o.VerificationStatus, "Suspended", StringComparison.OrdinalIgnoreCase)),
                TotalApprovedEmployers = approved.Sum(o => o.EmployerProfiles.Count),
                TotalActiveJobListings = approved.Sum(o => o.JobListings.Count(j => j.IsActive == true)),
                TotalApprovedInternalEmployees = approved.Sum(o => o.EmployeeOrganizations.Count(
                    e => string.Equals(e.Status, "Approved", StringComparison.OrdinalIgnoreCase)))
            };
        }

        private async Task<Organization> GetOrThrowAsync(int organizationId)
        {
            return await _organizationRepository.GetByIdAsync(organizationId)
                ?? throw new NotFoundException($"Organization {organizationId} was not found.");
        }

        /// <summary>
        /// Fires the in-app notification and email that tell an Organization Admin their
        /// organization's verification status changed. Both are best-effort: a failure here must
        /// never roll back or mask the verification decision that already committed above, so
        /// each is wrapped independently and only logged on failure — same non-blocking
        /// side-effect pattern AuthService.RegisterOrganizationAsync already uses.
        /// </summary>
        private async Task NotifyOrganizationAdminAsync(Organization organization, string emailSubject, string message)
        {
            var adminUser = organization.OrganizationAdminProfile?.User;
            if (adminUser == null)
            {
                _logger.LogWarning(
                    "Organization {OrganizationId} has no Organization Admin profile to notify.",
                    organization.OrganizationId);
                return;
            }

            try
            {
                await _notificationService.CreateNotificationAsync(adminUser.UserId, message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to create in-app notification for organization {OrganizationId}.",
                    organization.OrganizationId);
            }

            try
            {
                await _emailService.SendEmailAsync(adminUser.Email, emailSubject, message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to send email for organization {OrganizationId}.",
                    organization.OrganizationId);
            }
        }

        private static OrganizationSummaryDto MapToSummaryDto(Organization o) => new()
        {
            OrganizationId = o.OrganizationId,
            Name = o.Name,
            OfficialEmail = o.OfficialEmail,
            Website = o.Website,
            VerificationStatus = o.VerificationStatus,
            CreatedAt = o.CreatedAt,
            AdminFullName = o.OrganizationAdminProfile?.User?.FullName,
            AdminEmail = o.OrganizationAdminProfile?.User?.Email,
            EmployerCount = o.EmployerProfiles.Count,
            ApprovedEmployeeCount = o.EmployeeOrganizations.Count(e => string.Equals(e.Status, "Approved", StringComparison.OrdinalIgnoreCase)),
            ActiveJobCount = o.JobListings.Count(j => j.IsActive == true)
        };

        private static OrganizationDetailDto MapToDetailDto(Organization o) => new()
        {
            OrganizationId = o.OrganizationId,
            Name = o.Name,
            OfficialEmail = o.OfficialEmail,
            Website = o.Website,
            VerificationStatus = o.VerificationStatus,
            CreatedAt = o.CreatedAt,
            AdminFullName = o.OrganizationAdminProfile?.User?.FullName,
            AdminEmail = o.OrganizationAdminProfile?.User?.Email,
            EmployerCount = o.EmployerProfiles.Count,
            ApprovedEmployeeCount = o.EmployeeOrganizations.Count(e => string.Equals(e.Status, "Approved", StringComparison.OrdinalIgnoreCase)),
            ActiveJobCount = o.JobListings.Count(j => j.IsActive == true),
            LogoUrl = o.LogoUrl,
            Description = o.Description,
            RejectionReason = o.RejectionReason,
            VerifiedAt = o.VerifiedAt,
            UpdatedAt = o.UpdatedAt
        };
    }
}
