using System;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// A specific learning resource recommended to a specific candidate, with the
    /// AI-generated rationale for why it was suggested (Phase 7).
    /// </summary>
    public class LearningRecommendation
    {
        public int LearningRecommendationId { get; set; }

        public int JobSeekerProfileId { get; set; }

        public int LearningResourceId { get; set; }

        /// <summary>AI-generated explanation of why this resource was recommended.</summary>
        public string? Rationale { get; set; }

        public DateTime? RecommendedAt { get; set; }

        public bool? IsDismissed { get; set; }

        public virtual JobSeekerProfile JobSeekerProfile { get; set; } = null!;

        public virtual LearningResource LearningResource { get; set; } = null!;
    }
}
