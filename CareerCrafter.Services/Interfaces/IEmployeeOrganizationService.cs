using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IEmployeeOrganizationService
    {
        // Job Seeker-facing (Internal Mobility request flow)
        Task<List<OrganizationPickerDto>> GetJoinableOrganizationsAsync();
        Task<List<EmployerPickerDto>> GetJoinableEmployersAsync(int organizationId);
        Task<EmployeeOrganizationSummaryDto> SubmitRequestAsync(int jobSeekerUserId, SubmitEmployeeOrganizationRequestDto dto);
        Task<List<EmployeeOrganizationSummaryDto>> GetMyRequestsAsync(int jobSeekerUserId);

        // Organization Admin-facing review queue
        Task<List<EmployeeOrganizationSummaryDto>> GetByOrganizationAsync(int organizationId, string? status);
        Task<EmployeeOrganizationSummaryDto> ApproveAsync(int organizationId, int employeeOrganizationId, ReviewEmployeeOrganizationRequestDto dto);
        Task<EmployeeOrganizationSummaryDto> RejectAsync(int organizationId, int employeeOrganizationId, RejectEmployeeOrganizationRequestDto dto);

        /// <summary>
        /// System-triggered counterpart to <see cref="SubmitRequestAsync"/> (Enterprise
        /// Architecture Refactor, Phase 5) — called by ApplicationService when an Application's
        /// status is set to "Hired". Being hired is itself the approval, so this either
        /// auto-approves the candidate's existing Pending request for the hiring Employer's
        /// Organization, or creates a new already-Approved record directly — it never creates a
        /// Pending row the way <see cref="SubmitRequestAsync"/> does. No-op if the candidate is
        /// already an approved internal employee of that same Organization. Never throws for a
        /// "business as usual" outcome — callers should still treat this as a non-blocking
        /// side effect of the hiring decision, same as the existing email/notification calls.
        /// </summary>
        Task CreateFromHireAsync(int jobSeekerProfileId, int employerProfileId, int applicationId, string jobTitle);
    }
}
