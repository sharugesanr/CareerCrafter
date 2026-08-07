using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Generates and stores the embedding vector for a JobListing (Phase 5 / T39), via the
    /// provider-agnostic IEmbeddingService (HuggingFace today). Used both inline — by
    /// JobListingService right after a listing is created/edited (T47) — and in bulk by the
    /// one-time backfill job for listings that predate this phase.
    /// </summary>
    public interface IJobEmbeddingService
    {
        Task GenerateAndStoreEmbeddingAsync(JobListing job, CancellationToken cancellationToken = default);

        Task<JobEmbeddingBackfillResultDto> BackfillAllAsync(CancellationToken cancellationToken = default);
    }
}
