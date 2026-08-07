using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IEmployerService
    {
        Task<EmployerProfileDto> GetProfileAsync(int userId);
        Task<EmployerProfileDto> UpdateProfileAsync(int userId, UpdateEmployerProfileDto dto);

        // Enterprise Architecture Refactor, Phase 4 — Organization Admin's Employer management.
        Task<EmployerSummaryDto> CreateEmployerAsync(int organizationId, CreateEmployerDto dto);
        Task<List<EmployerSummaryDto>> GetByOrganizationAsync(int organizationId);
        Task<EmployerSummaryDto> DisableEmployerAsync(int organizationId, int employerProfileId);
        Task<EmployerSummaryDto> EnableEmployerAsync(int organizationId, int employerProfileId);
    }
}
