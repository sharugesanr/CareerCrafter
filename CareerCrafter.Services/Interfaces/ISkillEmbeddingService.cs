using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Generates and stores the embedding vector for one SkillProfile row (Phase 5 / T40).
    /// Called inline right after a skill is added manually or extracted from a resume, and in
    /// bulk by the one-time backfill job for rows that predate this phase.
    /// </summary>
    public interface ISkillEmbeddingService
    {
        Task GenerateAndStoreEmbeddingAsync(SkillProfile skillProfile, CancellationToken cancellationToken = default);

        Task<SkillEmbeddingBackfillResultDto> BackfillAllAsync(CancellationToken cancellationToken = default);
    }
}
