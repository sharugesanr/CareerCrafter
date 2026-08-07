using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>
    /// Data access for <see cref="EmployeeOrganization"/> requests — the Internal Mobility
    /// request/approve/reject workflow (Enterprise Architecture Refactor, Phase 4). Kept separate
    /// from <see cref="IJobSeekerRepository"/>/<see cref="IEmployerRepository"/> since this is its
    /// own growing surface: a candidate's own request history today, Organization Admin review
    /// today, and (from Phase 5 onward) an automatic trigger fired when a hiring decision on a
    /// JobListing Application is marked "Hired".
    /// </summary>
    public interface IEmployeeOrganizationRepository
    {
        Task<EmployeeOrganization?> GetByIdAsync(int employeeOrganizationId);

        /// <summary>Full request history for one candidate, newest first.</summary>
        Task<List<EmployeeOrganization>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId);

        /// <summary>Organization Admin's review queue, optionally filtered to a single Status.</summary>
        Task<List<EmployeeOrganization>> GetByOrganizationIdAsync(int organizationId, string? status);

        /// <summary>
        /// True if this candidate already has a Pending request awaiting review anywhere on the
        /// platform — enforces "one outstanding request at a time" so a candidate can't flood
        /// multiple organizations with simultaneous requests. Independent of (and in addition to)
        /// the DB-level filtered unique index that caps Approved memberships at one.
        /// </summary>
        Task<bool> HasPendingRequestAsync(int jobSeekerProfileId);

        Task AddAsync(EmployeeOrganization employeeOrganization);
        Task SaveChangesAsync();
    }
}
