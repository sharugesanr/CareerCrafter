using CareerCrafter.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IJobListingService
    {
        Task<JobListingDto> CreateJobAsync(int userId, CreateJobListingDto dto);
        Task<JobListingDto> UpdateJobAsync(int userId, int jobId, UpdateJobListingDto dto);
        Task SoftDeleteJobAsync(int userId, int jobId);
        Task<JobListingDto?> GetJobByIdAsync(int jobId);

        Task<List<JobListingDto>> GetRecommendedJobsAsync(int userId);
        Task<PagedResultDto<JobListingDto>> SearchJobsAsync(JobSearchDto searchDto);
        Task<List<JobListingDto>> GetMyListingsAsync(int userId);
        Task ReactivateJobAsync(int userId, int jobId);

        /// <summary>Full match explanation for one job (Phase 5 / T44-T46) — score breakdown plus a human-readable rationale.</summary>
        Task<MatchExplanationDto> GetMatchExplanationAsync(int userId, int jobId);

        /// <summary>Scored, internal-only listings for Internal Mobility (Phase 7 / T53-T54) — restricted to internal employees.</summary>
        Task<List<JobListingDto>> GetInternalMobilityJobsAsync(int userId);
    }
}
