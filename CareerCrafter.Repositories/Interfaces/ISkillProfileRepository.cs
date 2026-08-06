using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface ISkillProfileRepository
    {
        Task<List<SkillProfile>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId);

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
