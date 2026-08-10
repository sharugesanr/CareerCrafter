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
        private readonly IApplicationRepository _applicationRepository;
        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;
        private readonly ILogger<EmployeeOrganizationService> _logger;

        public EmployeeOrganizationService(
            IEmployeeOrganizationRepository employeeOrganizationRepository,
            IOrganizationRepository organizationRepository,
            IEmployerRepository employerRepository,
            IJobSeekerRepository jobSeekerRepository,
            IDepartmentRepository departmentRepository,
            IApplicationRepository applicationRepository,
            INotificationService notificationService,
            IEmailService emailService,
            ILogger<EmployeeOrganizationService> logger)
        {
            _employeeOrganizationRepository = employeeOrganizationRepository;
            _organizationRepository = organizationRepository;
            _employerRepository = employerRepository;
            _jobSeekerRepository = jobSeekerRepository;
            _departmentRepository = departmentRepository;
            _applicationRepository = applicationRepository;
            _notificationService = notificationService;
            _emailService = emailService;
            _logger = logger;
        }

        /// <summary>
        /// The set of OrganizationIds and EmployerProfileIds that have actually hired this
        /// candidate (Status = "Hired" on one of their Applications) — the real eligibility check
        /// behind the hire-gated Internal Mobility request flow (Enterprise Architecture Refactor,
        /// Phase 9). A candidate may have been hired more than once, by different Employers within
        /// the same or different Organizations, so both sets are used as-is (not just the single
        /// most recent hire).
        /// </summary>
        private async Task<(HashSet<int> OrganizationIds, HashSet<int> EmployerProfileIds)> GetHireEligibilityAsync(int jobSeekerProfileId)
        {
            var hiredApplications = await _applicationRepository.GetHiredApplicationsByJobSeekerAsync(jobSeekerProfileId);

            var organizationIds = hiredApplications
                .Select(a => a.Job.EmployerProfile.OrganizationId)
                .ToHashSet();

            var employerProfileIds = hiredApplications
                .Select(a => a.Job.EmployerProfileId)
                .ToHashSet();

            return (organizationIds, employerProfileIds);
        }

        public async Task<List<OrganizationPickerDto>> GetJoinableOrganizationsAsync(int jobSeekerUserId)
        {
            var jobSeekerProfile = await _jobSeekerRepository.GetProfileByUserIdAsync(jobSeekerUserId)
                ?? throw new NotFoundException("Job Seeker profile not found.");

            var (hiredOrganizationIds, _) = await GetHireEligibilityAsync(jobSeekerProfile.JobSeekerProfileId);
            if (hiredOrganizationIds.Count == 0)
                return new List<OrganizationPickerDto>();

            var organizations = await _organizationRepository.GetAllAsync("Approved");
            return organizations
                .Where(o => hiredOrganizationIds.Contains(o.OrganizationId))
                .Select(o => new OrganizationPickerDto { OrganizationId = o.OrganizationId, Name = o.Name })
                .OrderBy(o => o.Name)
                .ToList();
        }

        public async Task<List<EmployerPickerDto>> GetJoinableEmployersAsync(int jobSeekerUserId, int organizationId)
        {
            var jobSeekerProfile = await _jobSeekerRepository.GetProfileByUserIdAsync(jobSeekerUserId)
                ?? throw new NotFoundException("Job Seeker profile not found.");

            await GetApprovedOrganizationOrThrowAsync(organizationId);

            var (_, hiredEmployerProfileIds) = await GetHireEligibilityAsync(jobSeekerProfile.JobSeekerProfileId);
            if (hiredEmployerProfileIds.Count == 0)
                return new List<EmployerPickerDto>();

            var employers = await _employerRepository.GetByOrganizationIdAsync(organizationId);
            return employers
                .Where(e => string.Equals(e.Status, "Active", StringComparison.OrdinalIgnoreCase)
                    && hiredEmployerProfileIds.Contains(e.EmployerProfileId))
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

            // Enterprise Architecture Refactor, Phase 9: enforce, server-side, the eligibility
            // rule this whole workflow was always documented to have (see EmployeeOrganization's
            // class doc comment) but never actually checked — a candidate may only request to
            // join an organization/employer that has actually hired them (Status = "Hired" on one
            // of their Applications). Checked here in addition to the joinable-picker endpoints
            // filtering to the same set, since a client could otherwise submit this request
            // directly with any OrganizationId/EmployerProfileId it can guess.
            var (_, hiredEmployerProfileIds) = await GetHireEligibilityAsync(jobSeekerProfile.JobSeekerProfileId);
            if (!hiredEmployerProfileIds.Contains(dto.EmployerProfileId))
            {
                throw new ValidationException(
                    "You can only request to join an organization after you've applied for one of its jobs and been hired. " +
                    "Apply for an open role first — once an employer marks your application as Hired, you'll be able to submit this request.");
            }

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

        /// <summary>
        /// Revokes a previously-Approved internal-employee membership (Enterprise Architecture
        /// Refactor, Phase 9). Distinct from <see cref="RejectAsync"/>, which only ever applies to
        /// a Pending request that hasn't been decided yet — this is an adverse action against a
        /// candidate who was already an internal employee, so it requires its own mandatory
        /// reason (see <see cref="RemoveEmployeeOrganizationRequestDto"/>) and its own audit trail
        /// distinct from a rejection.
        /// </summary>
        public async Task<EmployeeOrganizationSummaryDto> RemoveAsync(int organizationId, int employeeOrganizationId, RemoveEmployeeOrganizationRequestDto dto)
        {
            var request = await GetRequestInOrganizationOrThrowAsync(organizationId, employeeOrganizationId);

            if (!string.Equals(request.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException($"Only an Approved internal employee can be removed. This request is currently {request.Status}.");

            request.Status = "Removed";
            request.AdminNotes = dto.AdminNotes;
            request.UpdatedAt = DateTime.Now;

            await _employeeOrganizationRepository.SaveChangesAsync();

            await NotifyCandidateAsync(
                request,
                "Your internal-employee status has been removed",
                $"Your internal-employee status with '{request.Organization.Name}' has been removed.\n\nReason: {dto.AdminNotes}");

            _logger.LogInformation(
                "Organization {OrganizationId} removed internal-employee status for EmployeeOrganization request {EmployeeOrganizationId}.",
                organizationId, employeeOrganizationId);

            return MapToSummaryDto(request);
        }

        /// <summary>
        /// Enterprise Architecture Refactor, Phase 5 — the hiring-flow trigger for internal-
        /// employee eligibility. Called by ApplicationService when an Application's status is
        /// set to "Hired". Reuses <see cref="IEmployeeOrganizationRepository.GetByJobSeekerProfileIdAsync"/>
        /// (the candidate's full request history) rather than adding a new repository query, so
        /// there's exactly one place that loads a candidate's EmployeeOrganization rows.
        /// </summary>
        public async Task CreateFromHireAsync(int jobSeekerProfileId, int employerProfileId, int applicationId, string jobTitle)
        {
            var employer = await _employerRepository.GetByIdAsync(employerProfileId)
                ?? throw new NotFoundException($"Employer {employerProfileId} was not found.");

            var existingRequests = await _employeeOrganizationRepository.GetByJobSeekerProfileIdAsync(jobSeekerProfileId);

            var alreadyApprovedHere = existingRequests.FirstOrDefault(r =>
                r.OrganizationId == employer.OrganizationId && string.Equals(r.Status, "Approved", StringComparison.OrdinalIgnoreCase));
            if (alreadyApprovedHere != null)
            {
                _logger.LogInformation(
                    "Job Seeker {JobSeekerProfileId} is already an approved internal employee of Organization {OrganizationId}; hire trigger for Application {ApplicationId} skipped.",
                    jobSeekerProfileId, employer.OrganizationId, applicationId);
                return;
            }

            var approvedElsewhere = existingRequests.FirstOrDefault(r =>
                r.OrganizationId != employer.OrganizationId && string.Equals(r.Status, "Approved", StringComparison.OrdinalIgnoreCase));
            if (approvedElsewhere != null)
            {
                // The filtered unique index (AppDbContext, Phase 1) allows only one Approved
                // EmployeeOrganization per candidate at a time. Being hired here doesn't
                // automatically displace an existing internal-employee membership at a different
                // organization — that's a deliberate decision a candidate or Organization Admin
                // should make explicitly, not something a hiring click should do silently. Skip,
                // non-blocking: the hiring decision itself still stands either way.
                _logger.LogWarning(
                    "Job Seeker {JobSeekerProfileId} is already an approved internal employee of a different Organization ({ExistingOrganizationId}); skipping automatic internal-employee creation for Organization {OrganizationId} triggered by hiring on Application {ApplicationId}.",
                    jobSeekerProfileId, approvedElsewhere.OrganizationId, employer.OrganizationId, applicationId);
                return;
            }

            var pendingHere = existingRequests.FirstOrDefault(r =>
                r.OrganizationId == employer.OrganizationId && string.Equals(r.Status, "Pending", StringComparison.OrdinalIgnoreCase));

            int savedRequestId;
            if (pendingHere != null)
            {
                // The candidate already self-submitted an Internal Mobility request for this
                // Organization (Phase 4) — being hired approves it, so auto-approve that request
                // rather than inserting a second, duplicate row. Re-point it at the Employer who
                // actually did the hiring, which may differ from whichever Employer the candidate
                // originally named when submitting the request.
                pendingHere.EmployerProfileId = employerProfileId;
                pendingHere.DepartmentId ??= employer.DepartmentId;
                pendingHere.Status = "Approved";
                pendingHere.JoinedDate = DateTime.Now;
                pendingHere.UpdatedAt = DateTime.Now;
                pendingHere.AdminNotes = $"Auto-approved: hired via job application #{applicationId} (\"{jobTitle}\").";

                await _employeeOrganizationRepository.SaveChangesAsync();
                savedRequestId = pendingHere.EmployeeOrganizationId;

                _logger.LogInformation(
                    "Auto-approved existing internal-employee request {EmployeeOrganizationId} for Job Seeker {JobSeekerProfileId} after being hired on Application {ApplicationId}.",
                    savedRequestId, jobSeekerProfileId, applicationId);
            }
            else
            {
                var newRequest = new EmployeeOrganization
                {
                    JobSeekerProfileId = jobSeekerProfileId,
                    OrganizationId = employer.OrganizationId,
                    EmployerProfileId = employerProfileId,
                    DepartmentId = employer.DepartmentId,
                    Status = "Approved",
                    JoinedDate = DateTime.Now,
                    AdminNotes = $"Auto-created: hired via job application #{applicationId} (\"{jobTitle}\").",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                await _employeeOrganizationRepository.AddAsync(newRequest);
                await _employeeOrganizationRepository.SaveChangesAsync();
                savedRequestId = newRequest.EmployeeOrganizationId;

                _logger.LogInformation(
                    "Created internal-employee record {EmployeeOrganizationId} for Job Seeker {JobSeekerProfileId} after being hired on Application {ApplicationId}.",
                    savedRequestId, jobSeekerProfileId, applicationId);
            }

            // Re-fetch with full includes (JobSeekerProfile.User, Organization) for the
            // notification below — the tracked entity above only has scalar FKs set/changed, not
            // necessarily the navigation properties NotifyCandidateAsync reads.
            var reloaded = await _employeeOrganizationRepository.GetByIdAsync(savedRequestId);
            if (reloaded != null)
            {
                await NotifyCandidateAsync(
                    reloaded,
                    "You're now an internal employee",
                    $"Congratulations — being hired for '{jobTitle}' has made you an internal employee of '{reloaded.Organization.Name}'.");
            }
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
