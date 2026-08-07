using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Common;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class SkillEmbeddingService : ISkillEmbeddingService
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly ILogger<SkillEmbeddingService> _logger;

        public SkillEmbeddingService(IEmbeddingService embeddingService, ISkillProfileRepository skillProfileRepo, ILogger<SkillEmbeddingService> logger)
        {
            _embeddingService = embeddingService;
            _skillProfileRepo = skillProfileRepo;
            _logger = logger;
        }

        private static string BuildEmbeddingText(SkillProfile skillProfile)
        {
            var name = skillProfile.SkillTaxonomy?.SkillName ?? skillProfile.SkillNameRaw;
            var parts = new List<string> { name };

            if (!string.IsNullOrWhiteSpace(skillProfile.SkillTaxonomy?.Category))
                parts.Add($"Category: {skillProfile.SkillTaxonomy!.Category}");

            if (!string.IsNullOrWhiteSpace(skillProfile.ProficiencyLevel))
                parts.Add($"Proficiency: {skillProfile.ProficiencyLevel}");

            return string.Join(", ", parts);
        }

        public async Task GenerateAndStoreEmbeddingAsync(SkillProfile skillProfile, CancellationToken cancellationToken = default)
        {
            var text = BuildEmbeddingText(skillProfile);
            var vector = await _embeddingService.GenerateEmbeddingAsync(text, cancellationToken);

            skillProfile.EmbeddingVector = EmbeddingVectorConverter.Serialize(vector);
            skillProfile.EmbeddingUpdatedAt = DateTime.UtcNow;

            await _skillProfileRepo.UpdateAsync(skillProfile);
            await _skillProfileRepo.SaveChangesAsync();
        }

        public async Task<SkillEmbeddingBackfillResultDto> BackfillAllAsync(CancellationToken cancellationToken = default)
        {
            var skillProfiles = await _skillProfileRepo.GetAllAsync();

            int processed = 0, skipped = 0, failed = 0;

            foreach (var skillProfile in skillProfiles)
            {
                if (!string.IsNullOrWhiteSpace(skillProfile.EmbeddingVector))
                {
                    skipped++;
                    continue;
                }

                try
                {
                    await GenerateAndStoreEmbeddingAsync(skillProfile, cancellationToken);
                    processed++;
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogWarning(ex, "Embedding backfill failed for SkillProfile {SkillProfileId}.", skillProfile.SkillProfileId);
                }
            }

            return new SkillEmbeddingBackfillResultDto
            {
                Processed = processed,
                Skipped = skipped,
                Failed = failed,
                Message = $"{processed} skill profile row(s) embedded, {skipped} already embedded, {failed} failed."
            };
        }
    }
}
