using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class SkillProfileRepository : ISkillProfileRepository
    {
        private readonly AppDbContext _context;

        public SkillProfileRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<SkillProfile>> GetByJobSeekerProfileIdAsync(int jobSeekerProfileId)
        {
            return await _context.SkillProfiles
                .Include(sp => sp.SkillTaxonomy)
                .Where(sp => sp.JobSeekerProfileId == jobSeekerProfileId)
                .OrderBy(sp => sp.Source)
                .ThenBy(sp => sp.SkillNameRaw)
                .ToListAsync();
        }

        public async Task<List<SkillProfile>> GetAllAsync()
        {
            return await _context.SkillProfiles
                .Include(sp => sp.SkillTaxonomy)
                .ToListAsync();
        }

        public async Task<List<SkillProfile>> GetByJobSeekerProfileIdAndSourceAsync(int jobSeekerProfileId, string source)
        {
            return await _context.SkillProfiles
                .Where(sp => sp.JobSeekerProfileId == jobSeekerProfileId && sp.Source == source)
                .ToListAsync();
        }

        public async Task<SkillProfile?> GetByIdAsync(int skillProfileId)
        {
            return await _context.SkillProfiles
                .Include(sp => sp.SkillTaxonomy)
                .FirstOrDefaultAsync(sp => sp.SkillProfileId == skillProfileId);
        }

        public async Task AddAsync(SkillProfile skillProfile)
        {
            await _context.SkillProfiles.AddAsync(skillProfile);
        }

        public async Task AddRangeAsync(IEnumerable<SkillProfile> skillProfiles)
        {
            await _context.SkillProfiles.AddRangeAsync(skillProfiles);
        }

        public Task UpdateAsync(SkillProfile skillProfile)
        {
            _context.SkillProfiles.Update(skillProfile);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(SkillProfile skillProfile)
        {
            _context.SkillProfiles.Remove(skillProfile);
            return Task.CompletedTask;
        }

        public Task DeleteRangeAsync(IEnumerable<SkillProfile> skillProfiles)
        {
            _context.SkillProfiles.RemoveRange(skillProfiles);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
