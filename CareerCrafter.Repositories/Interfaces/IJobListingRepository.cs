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
        Task<List<JobListing>> GetAllActiveAsync();

        /// <summary>Every listing regardless of IsActive, used by the Phase 5 / T39 embedding backfill job.</summary>
        Task<List<JobListing>> GetAllAsync();

        Task<List<JobListing>> GetByEmployerProfileIdAsync(int employerProfileId);
        Task AddAsync(JobListing job);
        Task UpdateAsync(JobListing job);
        Task SaveChangesAsync();
    }

}