using CareerCrafter.Core.Models;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface ISkillTaxonomyRepository
    {
        /// <summary>
        /// Exact-match lookup by canonical skill name first, then by alias, so normalization
        /// never falls back to a substring/LIKE match (which would let "Java" wrongly match
        /// inside "JavaScript"). Returns null if no confident match exists.
        /// </summary>
        Task<SkillTaxonomy?> FindBySkillNameOrAliasAsync(string skillName);

        Task AddAsync(SkillTaxonomy skillTaxonomy);

        Task SaveChangesAsync();
    }
}
