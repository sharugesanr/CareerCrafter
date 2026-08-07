using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>Data access for <see cref="Department"/> — an organization's own department catalog (Enterprise Architecture Refactor, Phase 4).</summary>
    public interface IDepartmentRepository
    {
        /// <summary>All departments for one organization, with EmployerProfiles/EmployeeOrganizations included so the service layer can compute counts without a second query.</summary>
        Task<List<Department>> GetByOrganizationIdAsync(int organizationId);

        Task<Department?> GetByIdAsync(int departmentId);

        /// <summary>Used to enforce the (OrganizationId, Name) uniqueness rule at the service layer before insert, mirroring the DB-level unique index.</summary>
        Task<Department?> GetByNameAsync(int organizationId, string name);

        Task AddAsync(Department department);
        Task SaveChangesAsync();
    }
}
