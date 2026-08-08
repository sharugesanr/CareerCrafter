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
    /// today, and — as of Phase 5 — the hiring-flow trigger fired when a JobListing Application's
    /// status is set to "Hired" (see EmployeeOrganizationService.CreateFromHireAsync). That
    /// trigger deliberately reuses <see cref="GetByJobSeekerProfileIdAsync"/> below rather than
    /// adding a dedicated query method, so there's exactly one place that loads a candidate's
    /// full EmployeeOrganization history.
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

        /// <summary>
        /// The OrganizationId of this candidate's current Approved membership, or null if they
        /// aren't an approved internal employee of any organization right now (Enterprise
        /// Architecture Refactor, Phase 6). A lean scalar query rather than the full
        /// <see cref="GetByJobSeekerProfileIdAsync"/> history — this is the real eligibility/
        /// scoping check the AI matching pipeline calls on every Internal Mobility request, so it
        /// stays cheap and doesn't pull in navigation properties nothing needs. At most one
        /// Approved row can exist per candidate (the Phase 1 filtered unique index), so there's
        /// never more than one result to pick from.
        /// </summary>
        Task<int?> GetApprovedOrganizationIdAsync(int jobSeekerProfileId);

        Task AddAsync(EmployeeOrganization employeeOrganization);
        Task SaveChangesAsync();
    }
}
