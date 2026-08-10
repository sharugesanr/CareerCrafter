using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// On-demand, per-resume match scoring against one job (Enterprise Architecture Refactor,
    /// Phase 9 / item 6) — lets a candidate with multiple resumes see, right on the apply screen,
    /// which one best fits the job they're about to apply for and why.
    ///
    /// Deliberately never touches SkillProfile or the embeddings pipeline: each resume's text is
    /// extracted and parsed (both already-cached operations — IResumeTextExtractorService reads
    /// the stored file, IResumeParsingService.ParseResumeTextAsync caches its Groq call per exact
    /// text for 24h) into a transient, non-persisted list of SkillProfile-shaped objects with only
    /// SkillNameRaw set, then run through the existing IMatchingService.ComputeMatch — the same
    /// quantitative scorer everything else uses. Because these transient skills carry no
    /// EmbeddingVector, ComputeMatch gracefully contributes 0 to the semantic-similarity term (see
    /// MatchingService.ComputeSemanticSimilarity), so a per-resume score reflects keyword overlap
    /// + location only (~40% of the normal weight) rather than the full semantic+keyword+location
    /// blend the candidate's aggregate profile-level score uses elsewhere. This is an intentional
    /// tradeoff to avoid an extra embeddings-API call per resume per job view; BuildExplanation
    /// below spells that difference out rather than implying the two scores are directly comparable.
    /// </summary>
    public class ResumeMatchService : IResumeMatchService
    {
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly IJobListingRepository _jobListingRepo;
        private readonly IResumeRepository _resumeRepo;
        private readonly IFileStorageService _fileStorage;
        private readonly IResumeTextExtractorService _textExtractor;
        private readonly IResumeParsingService _resumeParsingService;
        private readonly IMatchingService _matchingService;
        private readonly ILogger<ResumeMatchService> _logger;

        public ResumeMatchService(
            IJobSeekerRepository jobSeekerRepo,
            IJobListingRepository jobListingRepo,
            IResumeRepository resumeRepo,
            IFileStorageService fileStorage,
            IResumeTextExtractorService textExtractor,
            IResumeParsingService resumeParsingService,
            IMatchingService matchingService,
            ILogger<ResumeMatchService> logger)
        {
            _jobSeekerRepo = jobSeekerRepo;
            _jobListingRepo = jobListingRepo;
            _resumeRepo = resumeRepo;
            _fileStorage = fileStorage;
            _textExtractor = textExtractor;
            _resumeParsingService = resumeParsingService;
            _matchingService = matchingService;
            _logger = logger;
        }

        public async Task<List<ResumeMatchDto>> GetResumeMatchesForJobAsync(int userId, int jobId, CancellationToken cancellationToken = default)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId)
                ?? throw new NotFoundException("Job seeker profile not found.");

            var job = await _jobListingRepo.GetByIdAsync(jobId);
            if (job == null || job.IsActive == false)
                throw new NotFoundException("Job listing not found or is no longer active.");

            var resumes = await _resumeRepo.GetActiveByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);

            var results = new List<ResumeMatchDto>();
            foreach (var resume in resumes)
            {
                results.Add(await ScoreOneResumeAsync(job, profile, resume, cancellationToken));
            }

            return results;
        }

        private async Task<ResumeMatchDto> ScoreOneResumeAsync(JobListing job, JobSeekerProfile profile, Resume resume, CancellationToken cancellationToken)
        {
            try
            {
                if (!await _fileStorage.ExistsAsync(resume.FilePath, cancellationToken))
                    return Unanalyzable(resume, "This resume's file could not be found in storage.");

                if (!_textExtractor.CanExtract(resume.FileName))
                    return Unanalyzable(resume, "This resume's file format can't be analyzed automatically — try re-uploading it as a PDF or DOCX.");

                var fileBytes = await _fileStorage.ReadAllBytesAsync(resume.FilePath, cancellationToken);
                var text = await _textExtractor.ExtractTextAsync(fileBytes, resume.FileName, cancellationToken);
                if (string.IsNullOrWhiteSpace(text))
                    return Unanalyzable(resume, "No readable text could be extracted from this resume (it may be a scanned image with no text layer).");

                var parsed = await _resumeParsingService.ParseResumeTextAsync(text, cancellationToken);

                var transientSkills = parsed.Skills
                    .Where(s => !string.IsNullOrWhiteSpace(s.SkillName))
                    .Select(s => new SkillProfile
                    {
                        JobSeekerProfileId = profile.JobSeekerProfileId,
                        SkillNameRaw = s.SkillName.Trim(),
                        ProficiencyLevel = s.ProficiencyLevel,
                        YearsOfExperience = s.YearsOfExperience
                        // Deliberately never persisted (no AddAsync/SaveChangesAsync call anywhere
                        // in this service) and carries no EmbeddingVector — see class doc comment.
                    })
                    .ToList();

                var breakdown = _matchingService.ComputeMatch(job, profile, transientSkills);

                return new ResumeMatchDto
                {
                    ResumeId = resume.ResumeId,
                    FileName = resume.FileName,
                    OverallScore = breakdown.OverallScore,
                    ExplanationSummary = BuildExplanation(breakdown, transientSkills.Count),
                    MatchedSkills = breakdown.MatchedSkills,
                    MissingSkills = breakdown.MissingSkills,
                    Analyzed = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Per-resume match scoring failed for Resume {ResumeId} against Job {JobId}.",
                    resume.ResumeId, job.JobId);
                return Unanalyzable(resume, "This resume couldn't be analyzed right now. Please try again shortly.");
            }
        }

        private static ResumeMatchDto Unanalyzable(Resume resume, string reason) => new()
        {
            ResumeId = resume.ResumeId,
            FileName = resume.FileName,
            OverallScore = null,
            ExplanationSummary = reason,
            Analyzed = false
        };

        /// <summary>
        /// Deterministic, non-LLM explanation (same "never spend an extra AI call for a cheap
        /// quantitative recompute" principle as MatchResultService.BuildFallbackExplanation) —
        /// calling the AI explainability service here would mean a Groq call per resume per job
        /// view. Explicitly calls out that this score is keyword+location only, so it isn't read
        /// as directly comparable to the fuller profile-level match score shown elsewhere (which
        /// also blends in semantic similarity).
        /// </summary>
        private static string BuildExplanation(MatchScoreBreakdownDto breakdown, int skillsFoundInResume)
        {
            var matched = breakdown.MatchedSkills.Count > 0 ? string.Join(", ", breakdown.MatchedSkills) : "none";
            var missing = breakdown.MissingSkills.Count > 0 ? string.Join(", ", breakdown.MissingSkills) : "none";

            return $"Found {skillsFoundInResume} skill(s) in this resume. Matched: {matched}. Missing: {missing}. " +
                   "This score reflects keyword and location match for this specific resume (not the fuller semantic analysis used elsewhere).";
        }
    }
}
