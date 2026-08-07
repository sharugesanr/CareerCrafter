using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class MatchResultRepository : IMatchResultRepository
    {
        private readonly AppDbContext _context;

        public MatchResultRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<MatchResult?> GetByJobAndJobSeekerAsync(int jobId, int jobSeekerProfileId)
        {
            return await _context.MatchResults
                .FirstOrDefaultAsync(m => m.JobId == jobId && m.JobSeekerProfileId == jobSeekerProfileId);
        }

        public async Task AddAsync(MatchResult matchResult)
        {
            await _context.MatchResults.AddAsync(matchResult);
        }

        public Task UpdateAsync(MatchResult matchResult)
        {
            _context.MatchResults.Update(matchResult);
            return Task.CompletedTask;
        }

        public async Task DeleteByJobIdAsync(int jobId)
        {
            var stale = await _context.MatchResults
                .Where(m => m.JobId == jobId)
                .ToListAsync();

            if (stale.Count > 0)
                _context.MatchResults.RemoveRange(stale);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
