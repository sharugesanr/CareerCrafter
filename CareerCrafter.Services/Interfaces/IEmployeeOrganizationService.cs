using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IEmployeeOrganizationService
    {
        // Job Seeker-facing (Internal Mobility request flow)
        /// <summary>
        /// Organizations this candidate may request to join (Enterprise Architecture Refactor,
        /// Phase 9). Restricted to organizations that have actually hired this candidate for at
        /// least one job (Status = "Hired" on one of their Applications) — being Approved as an
        /// organization on the platform is no longer sufficient on its own. This closes the gap
        /// described on <see cref="Models.EmployeeOrganization"/>'s own class doc comment: "a
        /// candidate submits a request after being hired," which was documented but never
        /// actually enforced until now.
        /// </summary>
        Task<List<OrganizationPickerDto>> GetJoinableOrganizationsAsync(int jobSeekerUserId);

        /// <summary>Same hire-gating as <see cref="GetJoinableOrganizationsAsync"/>, scoped to Employers within one organization who hired this candidate.</summary>
        Task<List<EmployerPickerDto>> GetJoinableEmployersAsync(int jobSeekerUserId, int organizationId);
        Task<EmployeeOrganizationSummaryDto> SubmitRequestAsync(int jobSeekerUserId, SubmitEmployeeOrganizationRequestDto dto);
        Task<List<EmployeeOrganizationSummaryDto>> GetMyRequestsAsync(int jobSeekerUserId);

        // Organization Admin-facing review queue
        Task<List<EmployeeOrganizationSummaryDto>> GetByOrganizationAsync(int organizationId, string? status);
        Task<EmployeeOrganizationSummaryDto> ApproveAsync(int organizationId, int employeeOrganizationId, ReviewEmployeeOrganizationRequestDto dto);
        Task<EmployeeOrganizationSummaryDto> RejectAsync(int organizationId, int employeeOrganizationId, RejectEmployeeOrganizationRequestDto dto);

        /// <summary>
        /// Revokes a previously-Approved internal-employee membership (Enterprise Architecture
        /// Refactor, Phase 9) — sets Status to "Removed", freeing the filtered-unique-index slot
        /// so the candidate can be approved as an internal employee elsewhere afterward.
        /// </summary>
        Task<EmployeeOrganizationSummaryDto> RemoveAsync(int organizationId, int employeeOrganizationId, RemoveEmployeeOrganizationRequestDto dto);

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
