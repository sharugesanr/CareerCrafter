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
    public class SkillProfileService : ISkillProfileService
    {
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly ISkillNormalizationService _normalizationService;
        private readonly ISkillEmbeddingService _skillEmbeddingService;
        private readonly ILogger<SkillProfileService> _logger;

        public SkillProfileService(
            ISkillProfileRepository skillProfileRepo,
            IJobSeekerRepository jobSeekerRepo,
            ISkillNormalizationService normalizationService,
            ISkillEmbeddingService skillEmbeddingService,
            ILogger<SkillProfileService> logger)
        {
            _skillProfileRepo = skillProfileRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _normalizationService = normalizationService;
            _skillEmbeddingService = skillEmbeddingService;
            _logger = logger;
        }

        private static SkillProfileDto MapToDto(SkillProfile skillProfile)
        {
            return new SkillProfileDto
            {
                SkillProfileId = skillProfile.SkillProfileId,
                SkillName = skillProfile.SkillTaxonomy?.SkillName ?? skillProfile.SkillNameRaw,
                Category = skillProfile.SkillTaxonomy?.Category,
                ProficiencyLevel = skillProfile.ProficiencyLevel,
                YearsOfExperience = skillProfile.YearsOfExperience,
                Source = skillProfile.Source,
                CreatedAt = skillProfile.CreatedAt
            };
        }

        private async Task<JobSeekerProfile> GetOwnedProfileAsync(int userId)
        {
            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                throw new NotFoundException("Job seeker profile not found.");

            return profile;
        }

        public async Task<List<SkillProfileDto>> GetMySkillProfileAsync(int userId, CancellationToken cancellationToken = default)
        {
            var profile = await GetOwnedProfileAsync(userId);
            var skills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            return skills.Select(MapToDto).ToList();
        }

        public async Task<SkillProfileDto> AddSkillAsync(int userId, AddSkillProfileDto dto, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.SkillName))
                throw new ValidationException("Skill name is required.");

            var profile = await GetOwnedProfileAsync(userId);
            var taxonomyId = await _normalizationService.NormalizeAsync(dto.SkillName, cancellationToken);

            var existing = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            if (existing.Any(sp => sp.SkillTaxonomyId == taxonomyId))
                throw new DuplicateException("This skill is already on your profile.");

            var skillProfile = new SkillProfile
            {
                JobSeekerProfileId = profile.JobSeekerProfileId,
                SkillNameRaw = dto.SkillName.Trim(),
                SkillTaxonomyId = taxonomyId,
                ProficiencyLevel = dto.ProficiencyLevel,
                YearsOfExperience = dto.YearsOfExperience,
                Source = "Manual",
                CreatedAt = DateTime.UtcNow
            };

            await _skillProfileRepo.AddAsync(skillProfile);
            await _skillProfileRepo.SaveChangesAsync();

            // Phase 5 / T40: embed the new skill for semantic matching. Non-blocking on failure
            // — the skill itself is already saved; a missing embedding just means this one skill
            // is excluded from semantic similarity until a later successful embed/backfill.
            try
            {
                await _skillEmbeddingService.GenerateAndStoreEmbeddingAsync(skillProfile, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Embedding generation failed for SkillProfile {SkillProfileId}.", skillProfile.SkillProfileId);
            }

            var saved = await _skillProfileRepo.GetByIdAsync(skillProfile.SkillProfileId);
            return MapToDto(saved!);
        }

        public async Task<SkillProfileDto> UpdateSkillAsync(int userId, int skillProfileId, UpdateSkillProfileDto dto, CancellationToken cancellationToken = default)
        {
            var profile = await GetOwnedProfileAsync(userId);

            var skillProfile = await _skillProfileRepo.GetByIdAsync(skillProfileId);
            if (skillProfile == null)
                throw new NotFoundException("Skill profile entry not found.");

            if (skillProfile.JobSeekerProfileId != profile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to modify this skill entry.");

            skillProfile.ProficiencyLevel = dto.ProficiencyLevel;
            skillProfile.YearsOfExperience = dto.YearsOfExperience;
            skillProfile.UpdatedAt = DateTime.UtcNow;

            await _skillProfileRepo.UpdateAsync(skillProfile);
            await _skillProfileRepo.SaveChangesAsync();

            return MapToDto(skillProfile);
        }

        public async Task DeleteSkillAsync(int userId, int skillProfileId, CancellationToken cancellationToken = default)
        {
            var profile = await GetOwnedProfileAsync(userId);

            var skillProfile = await _skillProfileRepo.GetByIdAsync(skillProfileId);
            if (skillProfile == null)
                throw new NotFoundException("Skill profile entry not found.");

            if (skillProfile.JobSeekerProfileId != profile.JobSeekerProfileId)
                throw new UnauthorizedException("You are not authorized to delete this skill entry.");

            await _skillProfileRepo.DeleteAsync(skillProfile);
            await _skillProfileRepo.SaveChangesAsync();
        }

        public async Task ReplaceAIExtractedSkillsAsync(int jobSeekerProfileId, List<ParsedSkillDto> parsedSkills, CancellationToken cancellationToken = default)
        {
            var existingAIExtracted = await _skillProfileRepo.GetByJobSeekerProfileIdAndSourceAsync(jobSeekerProfileId, "AIExtracted");
            if (existingAIExtracted.Count > 0)
            {
                await _skillProfileRepo.DeleteRangeAsync(existingAIExtracted);
            }

            var seenTaxonomyIds = new HashSet<int>();
            var newRows = new List<SkillProfile>();

            foreach (var parsedSkill in parsedSkills)
            {
                if (string.IsNullOrWhiteSpace(parsedSkill.SkillName))
                    continue;

                var taxonomyId = await _normalizationService.NormalizeAsync(parsedSkill.SkillName, cancellationToken);

                // The LLM occasionally lists the same skill twice (e.g. under two headings) —
                // collapse to one AIExtracted row per resolved taxonomy entry.
                if (!seenTaxonomyIds.Add(taxonomyId))
                    continue;

                newRows.Add(new SkillProfile
                {
                    JobSeekerProfileId = jobSeekerProfileId,
                    SkillNameRaw = parsedSkill.SkillName.Trim(),
                    SkillTaxonomyId = taxonomyId,
                    ProficiencyLevel = parsedSkill.ProficiencyLevel,
                    YearsOfExperience = parsedSkill.YearsOfExperience,
                    Source = "AIExtracted",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (newRows.Count > 0)
            {
                await _skillProfileRepo.AddRangeAsync(newRows);
            }

            await _skillProfileRepo.SaveChangesAsync();

            // Phase 5 / T40: embed each newly-written AI-extracted skill for semantic matching.
            // Per-row try/catch so one embedding failure doesn't skip the rest of the resume's
            // skills — the resume upload itself already succeeded regardless of this step.
            foreach (var row in newRows)
            {
                try
                {
                    await _skillEmbeddingService.GenerateAndStoreEmbeddingAsync(row, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Embedding generation failed for AI-extracted SkillProfile {SkillProfileId}.", row.SkillProfileId);
                }
            }

            _logger.LogInformation("Replaced AI-extracted skills for JobSeekerProfile {JobSeekerProfileId}: {Count} skill(s) written.",
                jobSeekerProfileId, newRows.Count);
        }
    }
}
