using CareerCrafter.Core.DTOs;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Orchestrates Learning Recommendations (Phase 7 / T55-T57): skill-gap computation against
    /// one target job, resolving the gap to catalog resources, and an AI-written rationale per
    /// resource (with a deterministic fallback if Groq is unavailable).
    /// </summary>
    public interface ILearningRecommendationService
    {
        Task<LearningRecommendationResultDto> GetRecommendationsForJobAsync(int userId, int jobId, CancellationToken cancellationToken = default);

        /// <summary>Marks a recommendation as dismissed so it stops surfacing for this candidate.</summary>
        Task DismissRecommendationAsync(int userId, int learningRecommendationId);
    }
}
