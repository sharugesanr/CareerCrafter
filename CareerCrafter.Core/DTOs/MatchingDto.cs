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

    /// <summary>
    /// Per-resume match score for one job (Enterprise Architecture Refactor, Phase 9) — lets a
    /// candidate with multiple resumes see, right on the apply screen, which one best fits the
    /// job they're about to apply for and why. Computed on demand from a transient, non-persisted
    /// skill extraction of that one resume's text (see IResumeMatchService) — deliberately never
    /// written to SkillProfile, since that table has no per-resume attribution (Source is
    /// "Manual"/"AIExtracted" only, not tied to a specific ResumeId) and the candidate's real
    /// profile-level skills shouldn't shift every time they merely open this comparison view.
    /// </summary>
    public class ResumeMatchDto
    {
        public int ResumeId { get; set; }

        public string FileName { get; set; } = string.Empty;

        /// <summary>0-100. Null if the resume's text could not be read (see Analyzed below).</summary>
        public decimal? OverallScore { get; set; }

        public string ExplanationSummary { get; set; } = string.Empty;

        public List<string> MatchedSkills { get; set; } = new();

        public List<string> MissingSkills { get; set; } = new();

        /// <summary>
        /// False when this resume's file format couldn't be extracted to text (e.g. a legacy
        /// .doc, or a corrupted/scanned PDF with no extractable text layer) — OverallScore is
        /// null and ExplanationSummary explains why, rather than silently reporting a 0% match.
        /// </summary>
        public bool Analyzed { get; set; } = true;
    }
}
