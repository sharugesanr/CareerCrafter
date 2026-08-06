using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// A single structured skill entry for a candidate (one row per skill), sitting
    /// alongside the existing free-text JobSeekerProfile.Skills field rather than
    /// replacing it. Populated either manually or by the AI resume-parsing pipeline
    /// (Phase 4), and later embedded for semantic skill matching (Phase 5).
    /// </summary>
    public class SkillProfile
    {
        public int SkillProfileId { get; set; }

        public int JobSeekerProfileId { get; set; }

        /// <summary>
        /// The skill as originally captured (manual entry or raw AI extraction),
        /// kept even after normalization so the original wording is never lost.
        /// </summary>
        public string SkillNameRaw { get; set; } = null!;

        /// <summary>
        /// Resolved taxonomy entry, if this skill has been normalized. Null until
        /// the Phase 4 normalization step matches it to a canonical <see cref="SkillTaxonomy"/> row.
        /// </summary>
        public int? SkillTaxonomyId { get; set; }

        public string? ProficiencyLevel { get; set; }

        public decimal? YearsOfExperience { get; set; }

        /// <summary>
        /// "Manual" (entered by the candidate) or "AIExtracted" (produced by the
        /// Phase 4 resume-parsing pipeline).
        /// </summary>
        public string Source { get; set; } = "Manual";

        /// <summary>
        /// JSON-serialized embedding vector for this skill entry, populated in Phase 5 (T40).
        /// Null until then.
        /// </summary>
        public string? EmbeddingVector { get; set; }

        public DateTime? EmbeddingUpdatedAt { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public virtual JobSeekerProfile JobSeekerProfile { get; set; } = null!;

        public virtual SkillTaxonomy? SkillTaxonomy { get; set; }
    }
}
