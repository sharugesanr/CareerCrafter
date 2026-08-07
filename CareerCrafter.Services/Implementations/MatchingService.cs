using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Services.Common;
using CareerCrafter.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CareerCrafter.Services.Implementations
{
    public class MatchingService : IMatchingService
    {
        // Business-rule blend (T42): semantic similarity carries the most weight since it
        // captures meaning beyond exact keyword overlap (e.g. "Node.js" vs "backend
        // JavaScript"); keyword overlap keeps scoring grounded and explainable even when
        // embeddings aren't available yet for a listing/candidate; location is a minor
        // tie-breaker only. Weights sum to 1 so OverallScore stays within 0-100.
        private const double SemanticWeight = 0.6;
        private const double KeywordWeight = 0.3;
        private const double LocationWeight = 0.1;

        public MatchScoreBreakdownDto ComputeMatch(JobListing job, JobSeekerProfile profile, List<SkillProfile> candidateSkills)
        {
            var requiredSkills = ParseRequiredSkills(job.RequiredSkills);

            var candidateSkillNames = candidateSkills
                .Select(sp => sp.SkillTaxonomy?.SkillName ?? sp.SkillNameRaw)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var matchedSkills = requiredSkills
                .Where(required => candidateSkillNames.Any(candidate => string.Equals(candidate, required, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var missingSkills = requiredSkills
                .Except(matchedSkills, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var keywordOverlap = requiredSkills.Count == 0
                ? 0
                : (double)matchedSkills.Count / requiredSkills.Count;

            var semanticSimilarity = ComputeSemanticSimilarity(job, candidateSkills);
            var locationBonus = ComputeLocationBonus(job.Location, profile.Location);

            var overall = (SemanticWeight * semanticSimilarity) + (KeywordWeight * keywordOverlap) + (LocationWeight * locationBonus);
            overall = Math.Clamp(overall, 0, 1);

            return new MatchScoreBreakdownDto
            {
                OverallScore = Math.Round((decimal)(overall * 100), 2),
                SemanticSimilarity = Math.Round(semanticSimilarity, 4),
                KeywordOverlapScore = Math.Round(keywordOverlap, 4),
                LocationBonus = Math.Round(locationBonus, 4),
                MatchedSkills = matchedSkills,
                MissingSkills = missingSkills
            };
        }

        private static double ComputeSemanticSimilarity(JobListing job, List<SkillProfile> candidateSkills)
        {
            var jobVector = EmbeddingVectorConverter.Deserialize(job.EmbeddingVector);
            if (jobVector == null)
                return 0;

            var candidateVector = EmbeddingVectorConverter.MeanPool(
                candidateSkills.Select(sp => EmbeddingVectorConverter.Deserialize(sp.EmbeddingVector)));

            if (candidateVector == null)
                return 0;

            var similarity = EmbeddingVectorConverter.CosineSimilarity(jobVector, candidateVector);

            // Cosine similarity ranges [-1, 1]; a negative value isn't meaningfully "worse than
            // no signal at all" for this blended score, so clamp to [0, 1].
            return Math.Clamp(similarity, 0, 1);
        }

        private static double ComputeLocationBonus(string? jobLocation, string? candidateLocation)
        {
            if (string.IsNullOrWhiteSpace(jobLocation) || string.IsNullOrWhiteSpace(candidateLocation))
                return 0;

            return jobLocation.Contains(candidateLocation, StringComparison.OrdinalIgnoreCase) ||
                   candidateLocation.Contains(jobLocation, StringComparison.OrdinalIgnoreCase)
                ? 1
                : 0;
        }

        private static List<string> ParseRequiredSkills(string? requiredSkills)
        {
            if (string.IsNullOrWhiteSpace(requiredSkills))
                return new List<string>();

            return requiredSkills
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
