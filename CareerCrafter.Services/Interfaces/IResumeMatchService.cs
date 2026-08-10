using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// On-demand, per-resume match scoring against one job (Enterprise Architecture Refactor,
    /// Phase 9 / item 6) — lets a candidate with multiple resumes see, right on the apply screen,
    /// which resume best fits the job and why, before picking one to apply with. See
    /// ResumeMatchService for the full rationale on why this is a transient, non-persisted
    /// computation rather than something written to SkillProfile.
    /// </summary>
    public interface IResumeMatchService
    {
        /// <summary>One ResumeMatchDto per active resume the candidate has, scored against this job.</summary>
        Task<List<ResumeMatchDto>> GetResumeMatchesForJobAsync(int userId, int jobId, CancellationToken cancellationToken = default);
    }
}
