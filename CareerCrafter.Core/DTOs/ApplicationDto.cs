using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CareerCrafter.Core.DTOs
{
    public class ApplicationDto
    {
        public int ApplicationId { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string? Status { get; set; }
        public DateTime? AppliedAt { get; set; }
        public string? CoverNote { get; set; }
        public int ResumeId { get; set; }

        /// <summary>Populated once Phase 5 matching exists; null for applications predating it.</summary>
        public decimal? MatchScore { get; set; }

        /// <summary>Human-readable match rationale from the referenced MatchResult, if any.</summary>
        public string? MatchExplanationSummary { get; set; }

        /// <summary>
        /// False when the underlying job/Employer/Organization is no longer active/approved —
        /// e.g. the Employer who posted this job was disabled, or their Organization was
        /// suspended, after this application was submitted (Phase 9). The candidate's own My
        /// Applications page uses this to show "this job is no longer available" on the
        /// affected application instead of implying it's still live.
        /// </summary>
        public bool IsJobActive { get; set; } = true;
    }

    public class CreateApplicationDto
    {
        [Required]
        public int JobId { get; set; }

        [Required]
        public int ResumeId { get; set; }

        [MaxLength(1000)]
        public string? CoverNote { get; set; }
    }

    public class UpdateApplicationStatusDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }

    public class ApplicantDto
    {
        public int ApplicationId { get; set; }
        public string JobSeekerName { get; set; } = string.Empty;
        public string JobSeekerEmail { get; set; } = string.Empty;
        public string? Status { get; set; }
        public DateTime? AppliedAt { get; set; }
        public string? CoverNote { get; set; }
        public int ResumeId { get; set; }
        public string ResumeFileName { get; set; } = string.Empty;

        /// <summary>Populated once Phase 5 matching exists; null for applications predating it.</summary>
        public decimal? MatchScore { get; set; }

        /// <summary>Human-readable match rationale from the referenced MatchResult, if any.</summary>
        public string? MatchExplanationSummary { get; set; }
    }
}
