using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface ISkillProfileRepository
    {
        Task<List<SkillProfile>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId);

        /// <summary>Every skill-profile row across every candidate, used by the Phase 5 / T40 embedding backfill job.</summary>
        Task<List<SkillProfile>> GetAllAsync();

        Task<List<SkillProfile>> GetByJobSeekerProfileIdAndSourceAsync(int jobSeekerProfileId, string source);

        Task<SkillProfile?> GetByIdAsync(int skillProfileId);

        Task AddAsync(SkillProfile skillProfile);

        Task AddRangeAsync(IEnumerable<SkillProfile> skillProfiles);

        Task UpdateAsync(SkillProfile skillProfile);

        Task DeleteAsync(SkillProfile skillProfile);

        Task DeleteRangeAsync(IEnumerable<SkillProfile> skillProfiles);

        Task SaveChangesAsync();
    }
}
