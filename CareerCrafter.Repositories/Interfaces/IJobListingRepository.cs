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

        /// <summary>Active listings scoped to internal employees only, for the Internal Mobility view (Phase 7 / T53-T54).</summary>
        Task<List<JobListing>> GetAllActiveInternalOnlyAsync();

        /// <summary>Every listing regardless of IsActive, used by the Phase 5 / T39 embedding backfill job.</summary>
        Task<List<JobListing>> GetAllAsync();

        Task<List<JobListing>> GetByEmployerProfileIdAsync(int employerProfileId);
        Task AddAsync(JobListing job);
        Task UpdateAsync(JobListing job);
        Task SaveChangesAsync();
    }

}