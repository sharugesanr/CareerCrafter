using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class SkillTaxonomyRepository : ISkillTaxonomyRepository
    {
        private readonly AppDbContext _context;

        public SkillTaxonomyRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SkillTaxonomy?> FindBySkillNameOrAliasAsync(string skillName)
        {
            var normalized = skillName.Trim();

            var exact = await _context.SkillTaxonomies
                .FirstOrDefaultAsync(t => t.SkillName.ToLower() == normalized.ToLower());
            if (exact != null)
                return exact;

            // Alias comparison happens in memory, one exact per-alias string comparison at a
            // time, after splitting each row's AliasesCsv — never a SQL LIKE/Contains — so a
            // short skill name (e.g. "Java") can never falsely match inside a longer alias
            // (e.g. "JavaScript").
            var candidates = await _context.SkillTaxonomies
                .Where(t => t.AliasesCsv != null && t.AliasesCsv != "")
                .ToListAsync();

            return candidates.FirstOrDefault(t =>
                t.AliasesCsv!
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Any(alias => string.Equals(alias, normalized, StringComparison.OrdinalIgnoreCase)));
        }

        public async Task AddAsync(SkillTaxonomy skillTaxonomy)
        {
            await _context.SkillTaxonomies.AddAsync(skillTaxonomy);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
