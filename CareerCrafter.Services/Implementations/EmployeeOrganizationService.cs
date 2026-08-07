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
    /// <summary>
    /// Drives the Internal Mobility request workflow that makes a Job Seeker an Internal
    /// Employee of an Organization (Enterprise Architecture Refactor, Phase 4). A candidate
    /// submits a request naming both the target Organization and a specific Employer within it
    /// (EmployeeOrganization.EmployerProfileId is a required FK — see Models/EmployeeOrganization.cs),
    /// and that Organization's Organization Admin approves or rejects it. The one-approved-
    /// organization-at-a-time rule is enforced at the database level by a filtered unique index
    /// (see AppDbContext, Phase 1); this service additionally enforces one-PENDING-request-at-a-
    /// time so a candidate can't flood every organization on the platform with simultaneous requests.
    /// </summary>
    public class EmployeeOrganizationService : IEmployeeOrganizationService
    {
        private readonly IEmployeeOrganizationRepository _employeeOrganizationRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IEmployerRepository _employerRepository;
        private readonly IJobSeekerRepository _jobSeekerRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;
        private readonly ILogger<EmployeeOrganizationService> _logger;

        public EmployeeOrganizationService(
            IEmployeeOrganizationRepository employeeOrganizationRepository,
            IOrganizationRepository organizationRepository,
            IEmployerRepository employerRepository,
            IJobSeekerRepository jobSeekerRepository,
            IDepartmentRepository departmentRepository,
            INotificationService notificationService,
            IEmailService emailService,
            ILogger<EmployeeOrganizationService> logger)
        {
            _employeeOrganizationRepository = employeeOrganizationRepository;
            _organizationRepository = organizationRepository;
            _employerRepository = employerRepository;
            _jobSeekerRepository = jobSeekerRepository;
            _departmentRepository = departmentRepository;
            _notificationService = notificationService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<List<OrganizationPickerDto>> GetJoinableOrganizationsAsync()
        {
            var organizations = await _organizationRepository.GetAllAsync("Approved");
            return organizations
                .Select(o => new OrganizationPickerDto { OrganizationId = o.OrganizationId, Name = o.Name })
                .OrderBy(o => o.Name)
                .ToList();
        }

        public async Task<List<EmployerPickerDto>> GetJoinableEmployersAsync(int organizationId)
        {
            await GetApprovedOrganizationOrThrowAsync(organizationId);

            var employers = await _employerRepository.GetByOrganizationIdAsync(organizationId);
            return employers
                .Where(e => string.Equals(e.Status, "Active", StringComparison.OrdinalIgnoreCase))
                .Select(e => new EmployerPickerDto
                {
                    EmployerProfileId = e.EmployerProfileId,
                    FullName = e.User.FullName,
                    DepartmentName = e.AssignedDepartment?.Name,
                    Designation = e.Designation
                })
                .ToList();
        }

        public async Task<EmployeeOrganizationSummaryDto> SubmitRequestAsync(int jobSeekerUserId, SubmitEmployeeOrganizationRequestDto dto)
        {
            var jobSeekerProfile = await _jobSeekerRepository.GetProfileByUserIdAsync(jobSeekerUserId)
                ?? throw new NotFoundException("Job Seeker profile not found.");

            var organization = await GetApprovedOrganizationOrThrowAsync(dto.OrganizationId);

            var employer = await _employerRepository.GetByIdAsync(dto.EmployerProfileId)
                ?? throw new NotFoundException($"Employer {dto.EmployerProfileId} was not found.");

            if (employer.OrganizationId != dto.OrganizationId)
                throw new ValidationException($"Employer {dto.EmployerProfileId} does not belong to the selected organization.");

            if (!string.Equals(employer.Status, "Active", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("The selected employer is not currently active.");

            if (await _employeeOrganizationRepository.HasPendingRequestAsync(jobSeekerProfile.JobSeekerProfileId))
            {
                throw new ValidationException(
                    "You already have a pending internal-employee request awaiting review. " +
                    "Please wait for it to be resolved before submitting another.");
            }

            var request = new EmployeeOrganization
            {
                JobSeekerProfile = jobSeekerProfile,
                Organization = organization,
                EmployerProfile = employer,
                Status = "Pending",
                Notes = dto.Notes,
                CreatedAt = DateTime.Now
            };

            await _employeeOrganizationRepository.AddAsync(request);
            await _employeeOrganizationRepository.SaveChangesAsync();

            await NotifyOrganizationAdminOfNewRequestAsync(organization, jobSeekerProfile);

            _logger.LogInformation(
                "Job Seeker {JobSeekerProfileId} submitted an internal-employee request for Organization {OrganizationId}.",
                jobSeekerProfile.JobSeekerProfileId, dto.OrganizationId);

            return MapToSummaryDto(request);
        }

        public async Task<List<EmployeeOrganizationSummaryDto>> GetMyRequestsAsync(int jobSeekerUserId)
        {
            var jobSeekerProfile = await _jobSeekerRepository.GetProfileByUserIdAsync(jobSeekerUserId)
                ?? throw new NotFoundException("Job Seeker profile not found.");

            var requests = await _employeeOrganizationRepository.GetByJobSeekerProfileIdAsync(jobSeekerProfile.JobSeekerProfileId);
            return requests.Select(MapToSummaryDto).ToList();
        }

        public async Task<List<EmployeeOrganizationSummaryDto>> GetByOrganizationAsync(int organizationId, string? status)
        {
            var requests = await _employeeOrganizationRepository.GetByOrganizationIdAsync(organizationId, status);
            return requests.Select(MapToSummaryDto).ToList();
        }

        public async Task<EmployeeOrganizationSummaryDto> ApproveAsync(int organizationId, int employeeOrganizationId, ReviewEmployeeOrganizationRequestDto dto)
        {
            var request = await GetRequestInOrganizationOrThrowAsync(organizationId, employeeOrganizationId);

            if (!string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException($"Only Pending requests can be approved. This request is currently {request.Status}.");

            if (dto.DepartmentId.HasValue)
            {
                var department = await _departmentRepository.GetByIdAsync(dto.DepartmentId.Value)
                    ?? throw new NotFoundException($"Department {dto.DepartmentId.Value} was not found.");

                if (department.OrganizationId != organizationId)
                    throw new NotFoundException($"Department {dto.DepartmentId.Value} was not found.");

                request.AssignedDepartment = department;
            }

            request.Status = "Approved";
            request.EmployeeCode = dto.EmployeeCode;
            request.AdminNotes = dto.AdminNotes;
            request.JoinedDate = DateTime.Now;
            request.UpdatedAt = DateTime.Now;

            await _employeeOrganizationRepository.SaveChangesAsync();

            await NotifyCandidateAsync(
                request,
                "Your internal-employee request has been approved",
                $"Congratulations — your request to join '{request.Organization.Name}' as an internal employee has been approved.");

            _logger.LogInformation(
                "Organization {OrganizationId} approved EmployeeOrganization request {EmployeeOrganizationId}.",
                organizationId, employeeOrganizationId);

            return MapToSummaryDto(request);
        }

        public async Task<EmployeeOrganizationSummaryDto> RejectAsync(int organizationId, int employeeOrganizationId, RejectEmployeeOrganizationRequestDto dto)
        {
            var request = await GetRequestInOrganizationOrThrowAsync(organizationId, employeeOrganizationId);

            if (!string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException($"Only Pending requests can be rejected. This request is currently {request.Status}.");

            request.Status = "Rejected";
            request.AdminNotes = dto.AdminNotes;
            request.UpdatedAt = DateTime.Now;

            await _employeeOrganizationRepository.SaveChangesAsync();

            await NotifyCandidateAsync(
                request,
                "Your internal-employee request was not approved",
                $"Your request to join '{request.Organization.Name}' as an internal employee was not approved.\n\nReason: {dto.AdminNotes}");

            _logger.LogInformation(
                "Organization {OrganizationId} rejected EmployeeOrganization request {EmployeeOrganizationId}.",
                organizationId, employeeOrganizationId);

            return MapToSummaryDto(request);
        }

        private async Task<Organization> GetApprovedOrganizationOrThrowAsync(int organizationId)
        {
            var organization = await _organizationRepository.GetByIdAsync(organizationId)
                ?? throw new NotFoundException($"Organization {organizationId} was not found.");

            OrganizationAccessGuard.EnsureApproved(organization);
            return organization;
        }

        /// <summary>
        /// Fetches an EmployeeOrganization request and verifies it belongs to
        /// <paramref name="organizationId"/> — same cross-tenant guard as
        /// EmployerService.GetEmployerInOrganizationOrThrowAsync, so one organization's admin can
        /// never review another organization's requests by guessing an id.
        /// </summary>
        private async Task<EmployeeOrganization> GetRequestInOrganizationOrThrowAsync(int organizationId, int employeeOrganizationId)
        {
            var request = await _employeeOrganizationRepository.GetByIdAsync(employeeOrganizationId)
                ?? throw new NotFoundException($"Request {employeeOrganizationId} was not found.");

            if (request.OrganizationId != organizationId)
                throw new NotFoundException($"Request {employeeOrganizationId} was not found.");

            return request;
        }

        private async Task NotifyOrganizationAdminOfNewRequestAsync(Organization organization, JobSeekerProfile jobSeekerProfile)
        {
            var adminUser = organization.OrganizationAdminProfile?.User;
            if (adminUser == null)
            {
                _logger.LogWarning(
                    "Organization {OrganizationId} has no Organization Admin profile to notify of a new request.",
                    organization.OrganizationId);
                return;
            }

            try
            {
                await _notificationService.CreateNotificationAsync(
                    adminUser.UserId,
                    $"{jobSeekerProfile.User.FullName} has requested to join '{organization.Name}' as an internal employee.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to notify Organization Admin of a new request for Organization {OrganizationId}.",
                    organization.OrganizationId);
            }
        }

        /// <summary>
        /// Fires the in-app notification and email that tell a candidate their request's status
        /// changed. Both are best-effort — same non-blocking side-effect pattern as
        /// OrganizationService.NotifyOrganizationAdminAsync (Phase 3): a failure here must never
        /// roll back or mask the approve/reject decision that already committed above.
        /// </summary>
        private async Task NotifyCandidateAsync(EmployeeOrganization request, string emailSubject, string message)
        {
            var candidate = request.JobSeekerProfile?.User;
            if (candidate == null)
                return;

            try
            {
                await _notificationService.CreateNotificationAsync(candidate.UserId, message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create in-app notification for request {EmployeeOrganizationId}.", request.EmployeeOrganizationId);
            }

            try
            {
                await _emailService.SendEmailAsync(candidate.Email, emailSubject, message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send email for request {EmployeeOrganizationId}.", request.EmployeeOrganizationId);
            }
        }

        private static EmployeeOrganizationSummaryDto MapToSummaryDto(EmployeeOrganization e) => new()
        {
            EmployeeOrganizationId = e.EmployeeOrganizationId,
            JobSeekerProfileId = e.JobSeekerProfileId,
            JobSeekerFullName = e.JobSeekerProfile?.User?.FullName ?? string.Empty,
            JobSeekerEmail = e.JobSeekerProfile?.User?.Email ?? string.Empty,
            OrganizationId = e.OrganizationId,
            OrganizationName = e.Organization?.Name ?? string.Empty,
            EmployerProfileId = e.EmployerProfileId,
            EmployerFullName = e.EmployerProfile?.User?.FullName ?? string.Empty,
            DepartmentId = e.DepartmentId,
            DepartmentName = e.AssignedDepartment?.Name,
            Status = e.Status,
            EmployeeCode = e.EmployeeCode,
            JoinedDate = e.JoinedDate,
            Notes = e.Notes,
            AdminNotes = e.AdminNotes,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        };
    }
}
