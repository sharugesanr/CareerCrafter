using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{

    public class Application
    {
        public int ApplicationId { get; set; }

        public int JobId { get; set; }

        public int JobSeekerProfileId { get; set; }

        public int ResumeId { get; set; }

        public string? Status { get; set; }

        public DateTime? AppliedAt { get; set; }

        public string? CoverNote { get; set; }

        /// <summary>
        /// Snapshot of the match score (from <see cref="MatchResult"/>) at the time this
        /// application was submitted, populated once Phase 5 matching exists.
        /// </summary>
        public decimal? MatchScore { get; set; }

        /// <summary>
        /// Optional reference to the <see cref="MatchResult"/> whose explanation backs
        /// <see cref="MatchScore"/>. Nullable — most existing applications predate matching.
        /// </summary>
        public int? MatchResultId { get; set; }

        public virtual JobListing Job { get; set; } = null!;

        public virtual JobSeekerProfile JobSeekerProfile { get; set; } = null!;

        public virtual Resume Resume { get; set; } = null!;

        public virtual MatchResult? MatchResult { get; set; }
    }
}