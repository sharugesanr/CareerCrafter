using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// Canonical, normalized skill reference data. Resolves free-text variants
    /// (e.g. "ReactJS" / "React.js" / "React") to a single skill entity so
    /// skill profiling and matching operate on consistent skill names.
    /// </summary>
    public class SkillTaxonomy
    {
        public int SkillTaxonomyId { get; set; }

        public string SkillName { get; set; } = null!;

        public string? Category { get; set; }

        /// <summary>
        /// Comma-separated known synonyms/aliases for this skill (e.g. "ReactJS,React.js"),
        /// used by the normalization logic added in Phase 4.
        /// </summary>
        public string? AliasesCsv { get; set; }

        public DateTime? CreatedAt { get; set; }

        public virtual ICollection<SkillProfile> SkillProfiles { get; set; } = new List<SkillProfile>();

        public virtual ICollection<LearningResource> LearningResources { get; set; } = new List<LearningResource>();
    }
}
