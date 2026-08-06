using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{

    public class JobListing
    {
        public int JobId { get; set; }

        public int EmployerProfileId { get; set; }

        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string? Location { get; set; }

        public string? JobType { get; set; }

        public string? SalaryRange { get; set; }

        public string? RequiredSkills { get; set; }

        public DateTime? PostedAt { get; set; }

        public DateTime? Deadline { get; set; }

        public bool? IsActive { get; set; }

        /// <summary>
        /// True when this listing should only be visible/searchable to existing
        /// employees (Internal Mobility, Phase 7). Defaults to false — public by default.
        /// </summary>
        public bool? IsInternalOnly { get; set; }

        /// <summary>
        /// JSON-serialized embedding vector of this listing's description/requirements,
        /// populated in Phase 5 (T39) for semantic candidate matching.
        /// </summary>
        public string? EmbeddingVector { get; set; }

        public DateTime? EmbeddingUpdatedAt { get; set; }

        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

        public virtual ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();

        public virtual EmployerProfile EmployerProfile { get; set; } = null!;
    }
}