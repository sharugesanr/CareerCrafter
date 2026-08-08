using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IJobListingRepository
    {
        Task<JobListing?> GetByIdAsync(int jobId);

        /// <summary>
        /// Active, publicly visible listings only — excludes IsInternalOnly listings (Phase 7 /
        /// T53), since this backs the public search endpoint and the general recommendation pool.
        /// </summary>
        Task<List<JobListing>> GetAllActiveAsync();

        /// <summary>
        /// Active, internal-only listings belonging to ONE organization, for the Internal
        /// Mobility view (Phase 7 / T53-T54; scoped to a single organization since Enterprise
        /// Architecture Refactor Phase 6 — an internal employee of Organization A must never see
        /// Organization B's internal-only listings, which the prior unscoped signature allowed).
        /// </summary>
        Task<List<JobListing>> GetAllActiveInternalOnlyAsync(int organizationId);

        /// <summary>Every listing regardless of IsActive, used by the Phase 5 / T39 embedding backfill job.</summary>
        Task<List<JobListing>> GetAllAsync();

        Task<List<JobListing>> GetByEmployerProfileIdAsync(int employerProfileId);
        Task AddAsync(JobListing job);
        Task UpdateAsync(JobListing job);
        Task SaveChangesAsync();
    }

}