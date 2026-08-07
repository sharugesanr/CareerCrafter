using CareerCrafter.AI.Infrastructure.Caching;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.AI.Infrastructure.Prompts;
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
    public class LearningRecommendationService : ILearningRecommendationService
    {
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly IJobListingRepository _jobListingRepo;
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly ISkillGapService _skillGapService;
        private readonly ISkillTaxonomyRepository _skillTaxonomyRepo;
        private readonly ILearningResourceRepository _learningResourceRepo;
        private readonly ILearningRecommendationRepository _learningRecommendationRepo;
        private readonly IChatCompletionService _chatCompletionService;
        private readonly IPromptTemplateProvider _promptTemplateProvider;
        private readonly IAIResponseCache _responseCache;
        private readonly ILogger<LearningRecommendationService> _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public LearningRecommendationService(
            IJobSeekerRepository jobSeekerRepo,
            IJobListingRepository jobListingRepo,
            ISkillProfileRepository skillProfileRepo,
            ISkillGapService skillGapService,
            ISkillTaxonomyRepository skillTaxonomyRepo,
            ILearningResourceRepository learningResourceRepo,
            ILearningRecommendationRepository learningRecommendationRepo,
            IChatCompletionService chatCompletionService,
            IPromptTemplateProvider promptTemplateProvider,
            IAIResponseCache responseCache,
            ILogger<LearningRecommendationService> logger)
        {
            _jobSeekerRepo = jobSeekerRepo;
            _jobListingRepo = jobListingRepo;
            _skillProfileRepo = skillProfileRepo;
            _skillGapService = skillGapService;
            _skillTaxonomyRepo = skillTaxonomyRepo;
            _learningResourceRepo = learningResourceRepo;
            _learningRecommendationRepo = learningRecommendationRepo;
            _chatCompletionService = chatCompletionService;
            _promptTemplateProvider = promptTemplateProvider;
            _responseCache = responseCache;
            _logger = logger;
        }

        public async Task<LearningRecommendationResultDto> GetRecommendationsForJobAsync(int userId, int jobId, CancellationToken cancellationToken = default)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var job = await _jobListingRepo.GetByIdAsync(jobId);
            if (job == null || job.IsActive == false)
                throw new NotFoundException("Job listing not found or is no longer active.");

            var candidateSkills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            var missingSkills = _skillGapService.ComputeGap(job, profile, candidateSkills);

            if (missingSkills.Count == 0)
            {
                return new LearningRecommendationResultDto
                {
                    JobId = jobId,
                    Message = "You already meet all the listed required skills for this job — no learning gaps identified."
                };
            }

            // Resolve each missing skill name to a taxonomy entry via the same exact-name/alias
            // lookup Phase 4's normalization uses (never a fuzzy/LIKE match) — skills with no
            // taxonomy match yet just don't contribute a catalog resource, non-fatally.
            var taxonomyIds = new List<int>();
            foreach (var skillName in missingSkills)
            {
                var taxonomy = await _skillTaxonomyRepo.FindBySkillNameOrAliasAsync(skillName);
                if (taxonomy != null)
                    taxonomyIds.Add(taxonomy.SkillTaxonomyId);
            }

            var distinctTaxonomyIds = taxonomyIds.Distinct().ToList();
            if (distinctTaxonomyIds.Count == 0)
            {
                return new LearningRecommendationResultDto
                {
                    JobId = jobId,
                    MissingSkills = missingSkills,
                    Message = "No catalog resources are tagged to these skills yet. Ask an Admin to seed the learning catalog."
                };
            }

            var resources = await _learningResourceRepo.GetBySkillTaxonomyIdsAsync(distinctTaxonomyIds);
            if (resources.Count == 0)
            {
                return new LearningRecommendationResultDto
                {
                    JobId = jobId,
                    MissingSkills = missingSkills,
                    Message = "No catalog resources are tagged to these skills yet. Ask an Admin to seed the learning catalog."
                };
            }

            var rationaleByResourceId = await GetRationaleByResourceIdAsync(job, missingSkills, resources, profile.JobSeekerProfileId, cancellationToken);

            var pairs = new List<(LearningResource Resource, LearningRecommendation Rec)>();
            foreach (var resource in resources)
            {
                var existing = await _learningRecommendationRepo.GetByJobSeekerAndResourceIdAsync(profile.JobSeekerProfileId, resource.LearningResourceId);
                var rec = existing ?? new LearningRecommendation
                {
                    JobSeekerProfileId = profile.JobSeekerProfileId,
                    LearningResourceId = resource.LearningResourceId
                };

                rec.Rationale = rationaleByResourceId.TryGetValue(resource.LearningResourceId, out var rationale)
                    ? rationale
                    : BuildFallbackRationale(resource);
                rec.RecommendedAt = DateTime.UtcNow;

                if (existing == null)
                    await _learningRecommendationRepo.AddAsync(rec);
                else
                    await _learningRecommendationRepo.UpdateAsync(rec);

                pairs.Add((resource, rec));
            }

            await _learningRecommendationRepo.SaveChangesAsync();

            return new LearningRecommendationResultDto
            {
                JobId = jobId,
                MissingSkills = missingSkills,
                Recommendations = pairs.Select(p => new LearningRecommendationDto
                {
                    LearningRecommendationId = p.Rec.LearningRecommendationId,
                    Resource = new LearningResourceDto
                    {
                        LearningResourceId = p.Resource.LearningResourceId,
                        Title = p.Resource.Title,
                        Provider = p.Resource.Provider,
                        Url = p.Resource.Url,
                        ResourceType = p.Resource.ResourceType,
                        SkillName = p.Resource.SkillTaxonomy?.SkillName
                    },
                    Rationale = p.Rec.Rationale,
                    RecommendedAt = p.Rec.RecommendedAt,
                    IsDismissed = p.Rec.IsDismissed ?? false
                }).ToList()
            };
        }

        public async Task DismissRecommendationAsync(int userId, int learningRecommendationId)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            var rec = await _learningRecommendationRepo.GetByIdAsync(learningRecommendationId);
            if (rec == null || rec.JobSeekerProfileId != profile.JobSeekerProfileId)
                throw new NotFoundException("Learning recommendation not found.");

            rec.IsDismissed = true;
            await _learningRecommendationRepo.UpdateAsync(rec);
            await _learningRecommendationRepo.SaveChangesAsync();
        }

        private async Task<Dictionary<int, string>> GetRationaleByResourceIdAsync(
            JobListing job, List<string> missingSkills, List<LearningResource> resources, int jobSeekerProfileId, CancellationToken cancellationToken)
        {
            var template = _promptTemplateProvider.Get(PromptTemplateKeys.LearningRecommendationRationale);

            var cacheInput = string.Join("|", new[]
            {
                job.JobId.ToString(),
                jobSeekerProfileId.ToString(),
                string.Join(",", missingSkills.OrderBy(s => s, StringComparer.OrdinalIgnoreCase)),
                string.Join(",", resources.Select(r => r.LearningResourceId).OrderBy(id => id))
            });
            var cacheKey = AIResponseCacheKeyBuilder.Build(template.Key, template.Version, cacheInput);

            if (_responseCache.TryGet(cacheKey, out var cachedJson) && !string.IsNullOrWhiteSpace(cachedJson))
            {
                var cached = TryDeserialize(cachedJson!);
                if (cached != null)
                    return cached.Resources.ToDictionary(r => r.ResourceId, r => r.Rationale);
            }

            var resourceListText = string.Join("\n", resources.Select(r =>
                $"- ResourceId {r.LearningResourceId}: \"{r.Title}\" ({r.ResourceType ?? "resource"}) by {r.Provider ?? "an unspecified provider"}, addressing skill \"{r.SkillTaxonomy?.SkillName ?? "general"}\""));

            var userPrompt =
                $"Job title: {job.Title}\n" +
                $"Candidate's missing skills for this role: {string.Join(", ", missingSkills)}\n\n" +
                "Candidate-recommended resources:\n" + resourceListText + "\n\n" +
                "Respond with a single JSON object only, no markdown fences and no commentary, " +
                "matching exactly this shape:\n" +
                "{\"resources\":[{\"resourceId\":number,\"rationale\":string}]}";

            try
            {
                var turns = new List<ChatTurn> { new ChatTurn("user", userPrompt) };
                var result = await _chatCompletionService.CompleteAsync(template.SystemPrompt, turns, cancellationToken);
                var rawJson = StripMarkdownFences(result.Content);
                var parsed = TryDeserialize(rawJson);

                if (parsed == null || parsed.Resources.Count == 0)
                {
                    _logger.LogWarning(
                        "Learning rationale response for Job {JobId}/JobSeekerProfile {JobSeekerProfileId} could not be parsed; using per-resource fallback text.",
                        job.JobId, jobSeekerProfileId);
                    return new Dictionary<int, string>();
                }

                _responseCache.Set(cacheKey, rawJson, TimeSpan.FromHours(24));
                return parsed.Resources.ToDictionary(r => r.ResourceId, r => r.Rationale);
            }
            catch (AIServiceException ex)
            {
                _logger.LogWarning(ex,
                    "AI learning-rationale generation failed for Job {JobId}/JobSeekerProfile {JobSeekerProfileId}; using per-resource fallback text.",
                    job.JobId, jobSeekerProfileId);
                return new Dictionary<int, string>();
            }
        }

        private static string BuildFallbackRationale(LearningResource resource)
        {
            var skillName = resource.SkillTaxonomy?.SkillName ?? "the required";
            return $"Recommended to help build your {skillName} skills, which this role requires.";
        }

        private static string StripMarkdownFences(string content)
        {
            var trimmed = content.Trim();
            if (!trimmed.StartsWith("```"))
                return trimmed;

            var firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0)
                trimmed = trimmed[(firstNewline + 1)..];

            var closingFenceIndex = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (closingFenceIndex >= 0)
                trimmed = trimmed[..closingFenceIndex];

            return trimmed.Trim();
        }

        private static LearningRationaleResponseDto? TryDeserialize(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<LearningRationaleResponseDto>(json, JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
