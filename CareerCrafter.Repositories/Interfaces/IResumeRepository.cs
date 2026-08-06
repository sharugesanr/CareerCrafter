using CareerCrafter.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    public interface IResumeRepository
    {
        Task<Resume?> GetByIdAsync(int resumeId);
        Task<List<Resume>> GetActiveByJobSeekerProfileIdAsync(int jobSeekerProfileId);

        /// <summary>
        /// All active resumes across every candidate, used by the Phase 4 / T36 one-time AI
        /// skill-profile backfill job to parse resumes uploaded before this phase existed.
        /// </summary>
        Task<List<Resume>> GetAllActiveResumesAsync();

        Task AddAsync(Resume resume);
        Task UpdateAsync(Resume resume);
        Task SaveChangesAsync();
    }
}
