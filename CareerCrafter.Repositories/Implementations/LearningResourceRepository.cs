using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class LearningResourceRepository : ILearningResourceRepository
    {
        private readonly AppDbContext _context;

        public LearningResourceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<LearningResource>> GetBySkillTaxonomyIdsAsync(List<int> skillTaxonomyIds)
        {
            if (skillTaxonomyIds.Count == 0)
                return new List<LearningResource>();

            return await _context.LearningResources
                .Include(r => r.SkillTaxonomy)
                .Where(r => r.SkillTaxonomyId != null && skillTaxonomyIds.Contains(r.SkillTaxonomyId.Value))
                .ToListAsync();
        }

        public async Task<bool> AnyAsync()
        {
            return await _context.LearningResources.AnyAsync();
        }

        public async Task AddRangeAsync(IEnumerable<LearningResource> resources)
        {
            await _context.LearningResources.AddRangeAsync(resources);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
