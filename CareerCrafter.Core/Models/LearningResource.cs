using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// Catalog entry for a learning resource (course, article, video, certification)
    /// that can be recommended to close a candidate's skill gap. Optionally tagged to
    /// the taxonomy skill it addresses.
    /// </summary>
    public class LearningResource
    {
        public int LearningResourceId { get; set; }

        public string Title { get; set; } = null!;

        public string? Provider { get; set; }

        public string Url { get; set; } = null!;

        public string? ResourceType { get; set; }

        public int? SkillTaxonomyId { get; set; }

        public DateTime? CreatedAt { get; set; }

        public virtual SkillTaxonomy? SkillTaxonomy { get; set; }

        public virtual ICollection<LearningRecommendation> Recommendations { get; set; } = new List<LearningRecommendation>();
    }
}
