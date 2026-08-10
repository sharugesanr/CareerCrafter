using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class MatchResultService : IMatchResultService
    {
        private readonly IJobListingRepository _jobRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly IMatchResultRepository _matchResultRepo;
        private readonly IEmployeeOrganizationRepository _employeeOrganizationRepo;
        private readonly IMatchingService _matchingService;
        private readonly IExplainabilityService _explainabilityService;
        private readonly ILogger<MatchResultService> _logger;

        public MatchResultService(
            IJobListingRepository jobRepo,
            IJobSeekerRepository jobSeekerRepo,
            ISkillProfileRepository skillProfileRepo,
            IMatchResultRepository matchResultRepo,
            IEmployeeOrganizationRepository employeeOrganizationRepo,
            IMatchingService matchingService,
            IExplainabilityService explainabilityService,
            ILogger<MatchResultService> logger)
        {
            _jobRepo = jobRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _skillProfileRepo = skillProfileRepo;
            _matchResultRepo = matchResultRepo;
            _employeeOrganizationRepo = employeeOrganizationRepo;
            _matchingService = matchingService;
            _explainabilityService = explainabilityService;
            _logger = logger;
        }

        public async Task<MatchResult> ComputeAndPersistScoreAsync(JobListing job, JobSeekerProfile profile, CancellationToken cancellationToken = default)
        {
            var candidateSkills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            var breakdown = _matchingService.ComputeMatch(job, profile, candidateSkills);

            var existing = await _matchResultRepo.GetByJobAndJobSeekerAsync(job.JobId, profile.JobSeekerProfileId);
            var matchResult = existing ?? new MatchResult { JobId = job.JobId, JobSeekerProfileId = profile.JobSeekerProfileId };

            matchResult.OverallScore = breakdown.OverallScore;
            matchResult.ScoreBreakdownJson = JsonSerializer.Serialize(breakdown);
            matchResult.ComputedAt = DateTime.UtcNow;
            // ExplanationSummary is intentionally left untouched here — only ExplainMatchAsync
            // spends an LLM call to (re)generate it, so a quantitative-only recompute stays cheap.

            if (existing == null)
                await _matchResultRepo.AddAsync(matchResult);
            else
                await _matchResultRepo.UpdateAsync(matchResult);

            await _matchResultRepo.SaveChangesAsync();

            return matchResult;
        }

        public async Task<List<JobListingDto>> GetRecommendedJobsWithScoresAsync(int userId, int topN = 10, CancellationToken cancellationToken = default)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var jobs = await _jobRepo.GetAllActiveAsync();
            return await ScoreAndRankAsync(profile, jobs, topN);
        }

        public async Task<List<JobListingDto>> GetInternalMobilityRecommendationsAsync(int userId, int topN = 10, CancellationToken cancellationToken = default)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            // Enterprise Architecture Refactor, Phase 6: eligibility now reads the real
            // EmployeeOrganization relationship (an Approved membership) instead of the
            // deprecated JobSeekerProfile.IsInternalEmployee boolean — see that property's doc
            // comment. This also fixes a real cross-org leak: the old check only asked "is this
            // candidate ANY organization's internal employee" and then returned EVERY
            // organization's internal-only listings, not just their own organization's.
            var organizationId = await _employeeOrganizationRepo.GetApprovedOrganizationIdAsync(profile.JobSeekerProfileId);
            if (organizationId == null)
                throw new UnauthorizedException("Internal Mobility is only available to internal employees.");

            var jobs = await _jobRepo.GetAllActiveInternalOnlyAsync(organizationId.Value);
            return await ScoreAndRankAsync(profile, jobs, topN);
        }

        /// <summary>
        /// Shared scoring/ranking behind both the general recommendation pool and the Internal
        /// Mobility pool (Phase 7 / T53) — the two differ only in which listings are eligible,
        /// never in how they're scored or in the no-skills-yet fallback behavior.
        /// </summary>
        private async Task<List<JobListingDto>> ScoreAndRankAsync(JobSeekerProfile profile, List<JobListing> jobs, int topN)
        {
            if (jobs.Count == 0)
                return new List<JobListingDto>();

            var candidateSkills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);

            // No structured skills yet (candidate hasn't uploaded a resume or added any skill) —
            // fall back to newest listings rather than an empty page, same fallback behavior the
            // previous substring-based matcher had.
            if (candidateSkills.Count == 0 && string.IsNullOrWhiteSpace(profile.Skills))
            {
                return jobs
                    .OrderByDescending(j => j.PostedAt)
                    .Take(topN)
                    .Select(j => MapToScoredDto(j, null))
                    .ToList();
            }

            var scored = jobs
                .Select(j => new { Job = j, Breakdown = _matchingService.ComputeMatch(j, profile, candidateSkills) })
                .OrderByDescending(x => x.Breakdown.OverallScore)
                .ThenByDescending(x => x.Job.PostedAt)
                .Take(topN)
                .ToList();

            return scored.Select(x => MapToScoredDto(x.Job, x.Breakdown)).ToList();
        }

        public async Task<MatchExplanationDto> ExplainMatchAsync(int userId, int jobId, CancellationToken cancellationToken = default)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null || job.IsActive == false)
                throw new NotFoundException("Job listing not found or is no longer active.");

            return await ExplainAndPersistAsync(job, profile, cancellationToken);
        }

        public async Task<MatchExplanationDto> ExplainMatchForApplicationAsync(JobListing job, JobSeekerProfile profile, CancellationToken cancellationToken = default)
        {
            return await ExplainAndPersistAsync(job, profile, cancellationToken);
        }

        /// <summary>
        /// Shared core of <see cref="ExplainMatchAsync"/> and <see cref="ExplainMatchForApplicationAsync"/>
        /// (Enterprise Architecture Refactor, Phase 9) — computes the breakdown, generates the
        /// LLM explanation (with a deterministic fallback), and persists to the one MatchResult
        /// row for this job/candidate pair. The only difference between the two public callers is
        /// how the job/profile are resolved before reaching here (by the candidate's own userId
        /// vs. already-loaded entities from an Employer-authorized Application).
        /// </summary>
        private async Task<MatchExplanationDto> ExplainAndPersistAsync(JobListing job, JobSeekerProfile profile, CancellationToken cancellationToken)
        {
            var candidateSkills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            var breakdown = _matchingService.ComputeMatch(job, profile, candidateSkills);

            string explanation;
            try
            {
                explanation = await _explainabilityService.GenerateExplanationAsync(job, breakdown, cancellationToken);
            }
            catch (AIServiceException ex)
            {
                _logger.LogWarning(ex,
                    "AI match explanation failed for Job {JobId}/JobSeekerProfile {JobSeekerProfileId}; using a deterministic fallback.",
                    job.JobId, profile.JobSeekerProfileId);
                explanation = BuildFallbackExplanation(breakdown);
            }

            var existing = await _matchResultRepo.GetByJobAndJobSeekerAsync(job.JobId, profile.JobSeekerProfileId);
            var matchResult = existing ?? new MatchResult { JobId = job.JobId, JobSeekerProfileId = profile.JobSeekerProfileId };

            matchResult.OverallScore = breakdown.OverallScore;
            matchResult.ScoreBreakdownJson = JsonSerializer.Serialize(breakdown);
            matchResult.ExplanationSummary = explanation;
            matchResult.ComputedAt = DateTime.UtcNow;

            if (existing == null)
                await _matchResultRepo.AddAsync(matchResult);
            else
                await _matchResultRepo.UpdateAsync(matchResult);

            await _matchResultRepo.SaveChangesAsync();

            return new MatchExplanationDto
            {
                JobId = job.JobId,
                OverallScore = breakdown.OverallScore,
                ExplanationSummary = explanation,
                MatchedSkills = breakdown.MatchedSkills,
                MissingSkills = breakdown.MissingSkills,
                SemanticSimilarity = breakdown.SemanticSimilarity,
                KeywordOverlapScore = breakdown.KeywordOverlapScore,
                LocationBonus = breakdown.LocationBonus
            };
        }

        private static string BuildFallbackExplanation(MatchScoreBreakdownDto breakdown)
        {
            var matched = breakdown.MatchedSkills.Count > 0 ? string.Join(", ", breakdown.MatchedSkills) : "none";
            var missing = breakdown.MissingSkills.Count > 0 ? string.Join(", ", breakdown.MissingSkills) : "none";
            return $"Overall match score: {breakdown.OverallScore:0.##}/100. Matched skills: {matched}. Missing skills: {missing}.";
        }

        private static JobListingDto MapToScoredDto(JobListing job, MatchScoreBreakdownDto? breakdown)
        {
            return new JobListingDto
            {
                JobId = job.JobId,
                Title = job.Title,
                Description = job.Description,
                Location = job.Location,
                JobType = job.JobType,
                SalaryRange = job.SalaryRange,
                RequiredSkills = job.RequiredSkills,
                PostedAt = job.PostedAt,
                Deadline = job.Deadline,
                IsActive = job.IsActive,
                // Enterprise Architecture Refactor, Phase 5 migrated JobListingService/
                // ApplicationService off the legacy EmployerProfile.CompanyName column onto
                // Organization.Name but missed this call site — fixed here in Phase 6 while this
                // file was already open for the org-boundary rewire above.
                CompanyName = job.EmployerProfile.Organization.Name,
                Industry = job.EmployerProfile.Industry,
                MatchScore = breakdown?.OverallScore,
                IsInternalOnly = job.IsInternalOnly
            };
        }
    }
}
