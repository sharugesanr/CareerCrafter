using CareerCrafter.AI.Infrastructure.Caching;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.AI.Infrastructure.Prompts;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using CareerCrafter.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class ExplainabilityService : IExplainabilityService
    {
        private readonly IChatCompletionService _chatCompletionService;
        private readonly IPromptTemplateProvider _promptTemplateProvider;
        private readonly IAIResponseCache _responseCache;

        private const int MaxExplanationLength = 2000; // matches MatchResult.ExplanationSummary's column max length

        public ExplainabilityService(
            IChatCompletionService chatCompletionService,
            IPromptTemplateProvider promptTemplateProvider,
            IAIResponseCache responseCache)
        {
            _chatCompletionService = chatCompletionService;
            _promptTemplateProvider = promptTemplateProvider;
            _responseCache = responseCache;
        }

        public async Task<string> GenerateExplanationAsync(JobListing job, MatchScoreBreakdownDto breakdown, CancellationToken cancellationToken = default)
        {
            var template = _promptTemplateProvider.Get(PromptTemplateKeys.MatchExplanation);

            var cacheInput = string.Join("|", new[]
            {
                job.JobId.ToString(CultureInfo.InvariantCulture),
                breakdown.OverallScore.ToString(CultureInfo.InvariantCulture),
                string.Join(",", breakdown.MatchedSkills.OrderBy(s => s, StringComparer.OrdinalIgnoreCase)),
                string.Join(",", breakdown.MissingSkills.OrderBy(s => s, StringComparer.OrdinalIgnoreCase))
            });
            var cacheKey = AIResponseCacheKeyBuilder.Build(template.Key, template.Version, cacheInput);

            if (_responseCache.TryGet(cacheKey, out var cached) && !string.IsNullOrWhiteSpace(cached))
                return cached!;

            var userPrompt =
                $"Job title: {job.Title}\n" +
                $"Overall match score: {breakdown.OverallScore.ToString("0.##", CultureInfo.InvariantCulture)}/100\n" +
                $"Matched skills: {(breakdown.MatchedSkills.Count > 0 ? string.Join(", ", breakdown.MatchedSkills) : "none")}\n" +
                $"Missing skills: {(breakdown.MissingSkills.Count > 0 ? string.Join(", ", breakdown.MissingSkills) : "none")}\n\n" +
                "Write a concise 2-3 sentence explanation of this match for the candidate, referencing " +
                "the specific matched/missing skills above. Be factual — do not invent skills not listed.";

            var turns = new List<ChatTurn> { new ChatTurn("user", userPrompt) };
            var result = await _chatCompletionService.CompleteAsync(template.SystemPrompt, turns, cancellationToken);

            var explanation = result.Content.Trim();
            if (explanation.Length > MaxExplanationLength)
                explanation = explanation[..MaxExplanationLength];

            _responseCache.Set(cacheKey, explanation, TimeSpan.FromHours(24));

            return explanation;
        }
    }
}
