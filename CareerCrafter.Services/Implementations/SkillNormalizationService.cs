using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class SkillNormalizationService : ISkillNormalizationService
    {
        private readonly ISkillTaxonomyRepository _taxonomyRepo;
        private readonly ILogger<SkillNormalizationService> _logger;

        public SkillNormalizationService(ISkillTaxonomyRepository taxonomyRepo, ILogger<SkillNormalizationService> logger)
        {
            _taxonomyRepo = taxonomyRepo;
            _logger = logger;
        }

        public async Task<int> NormalizeAsync(string rawSkillName, CancellationToken cancellationToken = default)
        {
            var trimmed = rawSkillName.Trim();

            var existing = await _taxonomyRepo.FindBySkillNameOrAliasAsync(trimmed);
            if (existing != null)
                return existing.SkillTaxonomyId;

            var taxonomy = new SkillTaxonomy
            {
                SkillName = trimmed,
                CreatedAt = DateTime.UtcNow
            };

            await _taxonomyRepo.AddAsync(taxonomy);
            await _taxonomyRepo.SaveChangesAsync();

            _logger.LogInformation("Auto-created new SkillTaxonomy entry '{SkillName}' (Id {SkillTaxonomyId}) — no existing match found.",
                taxonomy.SkillName, taxonomy.SkillTaxonomyId);

            return taxonomy.SkillTaxonomyId;
        }
    }
}
