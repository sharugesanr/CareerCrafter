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
    }
}
