using CareerCrafter.Core.Models;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IMatchResultRepository
    {
        Task<MatchResult?> GetByJobAndJobSeekerAsync(int jobId, int jobSeekerProfileId);

        Task AddAsync(MatchResult matchResult);

        Task UpdateAsync(MatchResult matchResult);

        /// <summary>
        /// Removes every stored MatchResult for a job — called when the listing's text changes
        /// or it is deactivated (Phase 5 / T47), since a previously computed score/explanation no
        /// longer reflects the current listing. Recomputed lazily the next time it's needed.
        /// </summary>
        Task DeleteByJobIdAsync(int jobId);

        Task SaveChangesAsync();
    }
}
