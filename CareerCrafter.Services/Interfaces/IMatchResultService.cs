using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Orchestrates and persists candidate-to-job matching (Phase 5 / T41, T42, T45, T46) —
    /// the single entry point everything else calls into: JobListingService (recommendations),
    /// ApplicationService (score snapshot on apply), and the new match-explanation endpoint.
    /// </summary>
    public interface IMatchResultService
    {
        /// <summary>
        /// Computes and persists a quantitative-only score for an already-loaded job/candidate
        /// pair — no LLM call. Used when an application is submitted so every application
        /// carries a score snapshot even if the candidate never opened a full explanation.
        /// </summary>
        Task<MatchResult> ComputeAndPersistScoreAsync(JobListing job, JobSeekerProfile profile, CancellationToken cancellationToken = default);

        /// <summary>Quantitative-only scored/sorted recommendation list — replaces the old substring scorer (T41-T43).</summary>
        Task<List<JobListingDto>> GetRecommendedJobsWithScoresAsync(int userId, int topN = 10, CancellationToken cancellationToken = default);

        /// <summary>
        /// Same scoring as the general recommendation pool, but restricted to IsInternalOnly
        /// listings and callers who are flagged as internal employees (Phase 7 / T53-T54).
        /// </summary>
        Task<List<JobListingDto>> GetInternalMobilityRecommendationsAsync(int userId, int topN = 10, CancellationToken cancellationToken = default);

        /// <summary>Full explanation for one job (LLM-backed, with a deterministic fallback) — backs the T46 explain-a-match endpoint.</summary>
        Task<MatchExplanationDto> ExplainMatchAsync(int userId, int jobId, CancellationToken cancellationToken = default);
    }
}
