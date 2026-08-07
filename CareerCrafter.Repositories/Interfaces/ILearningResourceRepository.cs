using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>Catalog of learning resources (Phase 7 / T56) — seeded once by Admin, read by the recommendation engine.</summary>
    public interface ILearningResourceRepository
    {
        /// <summary>Catalog entries tagged to any of the given taxonomy skills, used to resolve a candidate's skill gap into concrete resources.</summary>
        Task<List<LearningResource>> GetBySkillTaxonomyIdsAsync(List<int> skillTaxonomyIds);

        Task<bool> AnyAsync();

        Task AddRangeAsync(IEnumerable<LearningResource> resources);

        Task SaveChangesAsync();
    }
}
