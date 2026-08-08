using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Core.DTOs
{
    public class AdminUserDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime? CreatedAt { get; set; }
    }

    public class AdminJobDto
    {
        public int JobId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public bool? IsActive { get; set; }
        public DateTime? PostedAt { get; set; }
    }

    public class PlatformStatsDto
    {
        public int TotalJobSeekers { get; set; }
        public int TotalEmployers { get; set; }
        public int TotalActiveJobs { get; set; }
        public int TotalApplications { get; set; }
    }

    public class AdminPurgeResultDto
    {
        public int Deleted { get; set; }

        public int Skipped { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Result of the one-time AI skill-profile backfill job (Phase 4 / T36), which runs the
    /// resume-parsing pipeline against resumes uploaded before this phase existed.
    /// </summary>
    public class SkillProfileBackfillResultDto
    {
        public int Processed { get; set; }

        public int Skipped { get; set; }

        public int Failed { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>Result of the one-time job-listing embedding backfill job (Phase 5 / T39).</summary>
    public class JobEmbeddingBackfillResultDto
    {
        public int Processed { get; set; }

        public int Skipped { get; set; }

        public int Failed { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>Result of the one-time skill-profile embedding backfill job (Phase 5 / T40).</summary>
    public class SkillEmbeddingBackfillResultDto
    {
        public int Processed { get; set; }

        public int Skipped { get; set; }

        public int Failed { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Aggregate quality of the matching engine's output across the whole platform (Phase 6 /
    /// T49) — how well job listings and candidates are matching, not any single pair.
    /// </summary>
    public class MatchQualityStatsDto
    {
        public int TotalMatchResultsComputed { get; set; }

        public decimal AverageOverallScore { get; set; }

        /// <summary>OverallScore &gt;= 80.</summary>
        public int ExcellentCount { get; set; }

        /// <summary>60 &lt;= OverallScore &lt; 80.</summary>
        public int GoodCount { get; set; }

        /// <summary>40 &lt;= OverallScore &lt; 60.</summary>
        public int FairCount { get; set; }

        /// <summary>OverallScore &lt; 40.</summary>
        public int PoorCount { get; set; }

        public int ApplicationsWithScoreCount { get; set; }

        /// <summary>Null if no application has a snapshot score yet.</summary>
        public decimal? AverageApplicationMatchScore { get; set; }
    }

    /// <summary>
    /// Application pipeline-funnel breakdown by status (Phase 6 / T50) — how applications move
    /// (or don't) from submission through to a decision.
    /// </summary>
    public class ApplicationFunnelStatsDto
    {
        public int TotalApplications { get; set; }

        public int AppliedCount { get; set; }

        public int ReviewedCount { get; set; }

        public int ShortlistedCount { get; set; }

        public int RejectedCount { get; set; }

        public int WithdrawnCount { get; set; }

        /// <summary>Percentage of all applications that reached Shortlisted.</summary>
        public decimal ShortlistRate { get; set; }

        /// <summary>Percentage of all applications that were Rejected.</summary>
        public decimal RejectionRate { get; set; }
    }

    /// <summary>Result of the one-time curated learning-resource catalog seed job (Phase 7 / T56).</summary>
    public class LearningResourceSeedResultDto
    {
        public int ResourcesCreated { get; set; }

        public int Skipped { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Result of the one-time demo-data seed job (Enterprise Architecture Refactor, Phase 8):
    /// creates a couple of fully Approved organizations with departments and employers, so a
    /// fresh database has something real to demo the Organization Admin Dashboard and Platform
    /// Admin Organizations tab against instead of just the "Legacy / Unassigned" backfill org.
    /// </summary>
    public class DemoOrganizationSeedResultDto
    {
        public int OrganizationsCreated { get; set; }

        public int DepartmentsCreated { get; set; }

        public int EmployersCreated { get; set; }

        public int Skipped { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}