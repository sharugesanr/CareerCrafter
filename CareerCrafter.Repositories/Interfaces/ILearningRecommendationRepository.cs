using CareerCrafter.Core.Models;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>Per-candidate recommended resources (Phase 7 / T55-T57).</summary>
    public interface ILearningRecommendationRepository
    {
        Task<LearningRecommendation?> GetByJobSeekerAndResourceIdAsync(int jobSeekerProfileId, int learningResourceId);

        Task<LearningRecommendation?> GetByIdAsync(int learningRecommendationId);

        Task AddAsync(LearningRecommendation recommendation);

        Task UpdateAsync(LearningRecommendation recommendation);

        Task SaveChangesAsync();
    }
}
