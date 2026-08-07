using System.Collections.Generic;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// Quantitative-only match score breakdown (Phase 5 / T41-T42) — no LLM call, cheap enough
    /// to compute for every job in a recommendation list. Serialized as-is into
    /// MatchResult.ScoreBreakdownJson so the same shape backs both the in-memory computation
    /// and the persisted record.
    /// </summary>
    public class MatchScoreBreakdownDto
    {
        /// <summary>0-100, the weighted blend of the three factors below.</summary>
        public decimal OverallScore { get; set; }

        /// <summary>0-1 cosine similarity between the job's embedding and the candidate's mean skill embedding.</summary>
        public double SemanticSimilarity { get; set; }

        /// <summary>0-1 ratio of the job's required skills the candidate's profile explicitly lists.</summary>
        public double KeywordOverlapScore { get; set; }

        /// <summary>0 or 1 — whether the job's and candidate's locations reference each other.</summary>
        public double LocationBonus { get; set; }

        public List<string> MatchedSkills { get; set; } = new();

        public List<string> MissingSkills { get; set; } = new();
    }

    /// <summary>
    /// Full match explanation for one job/candidate pair (Phase 5 / T44-T46) — the score
    /// breakdown plus the human-readable rationale (LLM-generated, or a deterministic
    /// fallback if the AI provider is unavailable).
    /// </summary>
    public class MatchExplanationDto
    {
        public int JobId { get; set; }

        public decimal OverallScore { get; set; }

        public string ExplanationSummary { get; set; } = string.Empty;

        public List<string> MatchedSkills { get; set; } = new();

        public List<string> MissingSkills { get; set; } = new();

        public double SemanticSimilarity { get; set; }

        public double KeywordOverlapScore { get; set; }

        public double LocationBonus { get; set; }
    }
}
