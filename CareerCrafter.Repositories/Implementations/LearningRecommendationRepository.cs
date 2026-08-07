using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class LearningRecommendationRepository : ILearningRecommendationRepository
    {
        private readonly AppDbContext _context;

        public LearningRecommendationRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<LearningRecommendation?> GetByJobSeekerAndResourceIdAsync(int jobSeekerProfileId, int learningResourceId)
        {
            return await _context.LearningRecommendations
                .FirstOrDefaultAsync(r => r.JobSeekerProfileId == jobSeekerProfileId && r.LearningResourceId == learningResourceId);
        }

        public async Task<LearningRecommendation?> GetByIdAsync(int learningRecommendationId)
        {
            return await _context.LearningRecommendations
                .Include(r => r.LearningResource)
                .ThenInclude(res => res.SkillTaxonomy)
                .FirstOrDefaultAsync(r => r.LearningRecommendationId == learningRecommendationId);
        }

        public async Task AddAsync(LearningRecommendation recommendation)
        {
            await _context.LearningRecommendations.AddAsync(recommendation);
        }

        public Task UpdateAsync(LearningRecommendation recommendation)
        {
            _context.LearningRecommendations.Update(recommendation);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
