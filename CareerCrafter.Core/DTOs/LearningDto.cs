using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>Catalog-entry view of a <see cref="Models.LearningResource"/>, for candidate-facing display.</summary>
    public class LearningResourceDto
    {
        public int LearningResourceId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Provider { get; set; }
        public string Url { get; set; } = string.Empty;
        public string? ResourceType { get; set; }
        public string? SkillName { get; set; }
    }

    /// <summary>One recommended resource for a specific candidate, with its AI-generated rationale.</summary>
    public class LearningRecommendationDto
    {
        public int LearningRecommendationId { get; set; }
        public LearningResourceDto Resource { get; set; } = null!;
        public string? Rationale { get; set; }
        public DateTime? RecommendedAt { get; set; }
        public bool IsDismissed { get; set; }
    }

    /// <summary>
    /// Result of generating/refreshing a candidate's learning path for one target job (Phase 7 /
    /// T55-T57) — the skill gap plus whatever catalog resources address it.
    /// </summary>
    public class LearningRecommendationResultDto
    {
        public int JobId { get; set; }

        /// <summary>Required skills on the job the candidate's SkillProfile doesn't currently cover.</summary>
        public List<string> MissingSkills { get; set; } = new();

        public List<LearningRecommendationDto> Recommendations { get; set; } = new();

        /// <summary>
        /// Set when there's nothing actionable to show — no skill gap, or no catalog resource
        /// covers the gap yet — so the UI can render a clear explanation instead of an empty list.
        /// </summary>
        public string? Message { get; set; }
    }

    /// <summary>
    /// Strict-JSON shape the Groq response for learning-rationale generation must match (see
    /// LearningRecommendationService) — one rationale per resource, keyed by LearningResourceId,
    /// mirroring the JSON-contract-plus-validation pattern ResumeParsingService established in Phase 4.
    /// </summary>
    public class LearningRationaleResponseDto
    {
        public List<LearningRationaleItemDto> Resources { get; set; } = new();
    }

    public class LearningRationaleItemDto
    {
        public int ResourceId { get; set; }
        public string Rationale { get; set; } = string.Empty;
    }
}
