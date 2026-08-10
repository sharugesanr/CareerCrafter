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
        /// listings belonging to the caller's own organization (Phase 7 / T53-T54; eligibility
        /// and scoping rewired in Enterprise Architecture Refactor Phase 6 from the deprecated
        /// JobSeekerProfile.IsInternalEmployee boolean onto the real, org-scoped
        /// EmployeeOrganization Approved membership). Throws UnauthorizedException if the caller
        /// isn't currently an approved internal employee of any organization.
        /// </summary>
        Task<List<JobListingDto>> GetInternalMobilityRecommendationsAsync(int userId, int topN = 10, CancellationToken cancellationToken = default);

        /// <summary>Full explanation for one job (LLM-backed, with a deterministic fallback) — backs the T46 explain-a-match endpoint.</summary>
        Task<MatchExplanationDto> ExplainMatchAsync(int userId, int jobId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Same explanation logic as <see cref="ExplainMatchAsync"/>, but for the Employer-facing
        /// side of an existing Application (Enterprise Architecture Refactor, Phase 9) — the
        /// caller (ApplicationService, already having verified the Employer owns this
        /// Application) passes the already-loaded JobListing and JobSeekerProfile directly rather
        /// than resolving them from a candidate's own userId, since the Employer viewing this
        /// isn't the candidate. Persists to the same MatchResult row a candidate would see for
        /// this job/profile pair, so both sides of an application always agree on one score.
        /// </summary>
        Task<MatchExplanationDto> ExplainMatchForApplicationAsync(JobListing job, JobSeekerProfile profile, CancellationToken cancellationToken = default);
    }
}
