using CareerCrafter.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    public interface IAdminService
    {
        Task<List<AdminUserDto>> GetAllUsersAsync();

        Task<List<AdminJobDto>> GetAllJobsAsync();

        Task<PlatformStatsDto> GetPlatformStatsAsync();

        Task<AdminPurgeResultDto> PurgeDeletedResumesAsync();

        /// <summary>
        /// One-time job (Phase 4 / T36): runs AI resume parsing against every active resume
        /// whose candidate has no AIExtracted skill-profile rows yet — i.e. resumes uploaded
        /// before this phase existed. Safe to re-run; already-parsed candidates are skipped.
        /// </summary>
        Task<SkillProfileBackfillResultDto> BackfillResumeSkillProfilesAsync();

        /// <summary>One-time job (Phase 5 / T39): embeds every job listing that doesn't have an embedding yet.</summary>
        Task<JobEmbeddingBackfillResultDto> BackfillJobEmbeddingsAsync();

        /// <summary>One-time job (Phase 5 / T40): embeds every skill-profile row that doesn't have an embedding yet.</summary>
        Task<SkillEmbeddingBackfillResultDto> BackfillSkillEmbeddingsAsync();

        /// <summary>Recruiter dashboard (Phase 6 / T49): aggregate quality of computed match scores across the platform.</summary>
        Task<MatchQualityStatsDto> GetMatchQualityStatsAsync();

        /// <summary>Recruiter dashboard (Phase 6 / T50): application pipeline-funnel breakdown by status.</summary>
        Task<ApplicationFunnelStatsDto> GetApplicationFunnelStatsAsync();

        /// <summary>
        /// One-time job (Phase 7 / T56): seeds a curated catalog of learning resources tagged to
        /// common taxonomy skills, since there's no external course-provider integration yet.
        /// Safe to re-run — skipped entirely once the catalog is non-empty.
        /// </summary>
        Task<LearningResourceSeedResultDto> SeedLearningResourcesAsync();

        /// <summary>
        /// One-time job (Enterprise Architecture Refactor, Phase 8): creates a couple of demo
        /// organizations — already Approved, each with departments and employers — via the real
        /// registration/approval/creation services (so passwords are properly hashed and every
        /// row is atomic), rather than raw SQL inserts. Safe to re-run; skipped once either demo
        /// organization already exists by name.
        /// </summary>
        Task<DemoOrganizationSeedResultDto> SeedDemoOrganizationsAsync();
    }
}
