using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IEmployerRepository
    {
        Task<EmployerProfile?> GetByUserIdAsync(int userId);

        /// <summary>
        /// Scoped lookup used by Organization-Admin-facing actions (Enterprise Architecture
        /// Refactor, Phase 4) — includes User/AssignedDepartment/JobListings so the service layer
        /// can map straight to EmployerSummaryDto without a second query.
        /// </summary>
        Task<EmployerProfile?> GetByIdAsync(int employerProfileId);

        /// <summary>
        /// All Employers belonging to one organization — powers the Organization Admin's
        /// Employer-management list and the internal-mobility employer picker.
        /// </summary>
        Task<List<EmployerProfile>> GetByOrganizationIdAsync(int organizationId);

        Task UpdateProfileAsync(EmployerProfile profile);
        Task SaveChangesAsync();
    }
}
