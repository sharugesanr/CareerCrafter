using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>
    /// Data access for <see cref="Organization"/> — the aggregate root of the Enterprise
    /// Architecture Refactor's hierarchy. Kept separate from <see cref="IAdminRepository"/>
    /// (which covers cross-cutting platform stats) since Organization management is its own
    /// growing surface: Phase 3 (Platform Admin verify/reject/suspend/list/analytics) today,
    /// Organization Admin's own organization-scoped queries from Phase 4 onward.
    /// </summary>
    public interface IOrganizationRepository
    {
        /// <summary>
        /// All organizations, optionally filtered to a single <see cref="Organization.VerificationStatus"/>
        /// value. Includes the Organization Admin's User, EmployerProfiles, JobListings, and
        /// EmployeeOrganizations so the service layer can compute list/analytics counts without
        /// N+1 queries.
        /// </summary>
        Task<List<Organization>> GetAllAsync(string? verificationStatus);

        /// <summary>Same includes as <see cref="GetAllAsync"/>, scoped to one organization. Null if not found.</summary>
        Task<Organization?> GetByIdAsync(int organizationId);

        Task SaveChangesAsync();
    }
}
