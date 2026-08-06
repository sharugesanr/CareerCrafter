using CareerCrafter.AI.Infrastructure.Caching;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.AI.Infrastructure.Prompts;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    public class ResumeParsingService : IResumeParsingService
    {
        private readonly IResumeTextExtractorService _textExtractor;
        private readonly IChatCompletionService _chatCompletionService;
        private readonly IPromptTemplateProvider _promptTemplateProvider;
        private readonly IAIResponseCache _responseCache;
        private readonly ISkillProfileService _skillProfileService;
        private readonly ILogger<ResumeParsingService> _logger;

        // Groq's free-tier models have a bounded context window; a resume rarely needs more
        // than this to extract skills/roles, so truncate defensively rather than risk a 4xx
        // from the provider on an unusually long document.
        private const int MaxResumeTextLength = 15000;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ResumeParsingService(
            IResumeTextExtractorService textExtractor,
            IChatCompletionService chatCompletionService,
            IPromptTemplateProvider promptTemplateProvider,
            IAIResponseCache responseCache,
            ISkillProfileService skillProfileService,
            ILogger<ResumeParsingService> logger)
        {
            _textExtractor = textExtractor;
            _chatCompletionService = chatCompletionService;
            _promptTemplateProvider = promptTemplateProvider;
            _responseCache = responseCache;
            _skillProfileService = skillProfileService;
            _logger = logger;
        }

        public async Task<ParsedResumeDto> ParseResumeTextAsync(string resumeText, CancellationToken cancellationToken = default)
        {
            var truncatedText = resumeText.Length > MaxResumeTextLength
                ? resumeText[..MaxResumeTextLength]
                : resumeText;

            var template = _promptTemplateProvider.Get(PromptTemplateKeys.ResumeParsing);
            var cacheKey = AIResponseCacheKeyBuilder.Build(template.Key, template.Version, truncatedText);

            if (_responseCache.TryGet(cacheKey, out var cachedJson) && cachedJson != null)
            {
                var cached = TryDeserialize(cachedJson);
                if (cached != null)
                    return cached;
            }

            var userPrompt =
                "Resume text:\n\n" + truncatedText + "\n\n" +
                "Respond with a single JSON object only, no markdown fences and no commentary, " +
                "matching exactly this shape:\n" +
                "{\"skills\":[{\"skillName\":string,\"proficiencyLevel\":string|null,\"yearsOfExperience\":number|null}]," +
                "\"roles\":[string],\"seniorityLevel\":string|null,\"certifications\":[string]}";

            var turns = new List<ChatTurn> { new ChatTurn("user", userPrompt) };

            var result = await _chatCompletionService.CompleteAsync(template.SystemPrompt, turns, cancellationToken);

            var rawJson = StripMarkdownFences(result.Content);
            var parsed = TryDeserialize(rawJson);

            if (parsed == null)
            {
                throw new AIServiceException("The AI resume-parsing response could not be parsed as valid JSON.");
            }

            _responseCache.Set(cacheKey, rawJson, TimeSpan.FromHours(24));

            return parsed;
        }

        public async Task ProcessResumeAsync(int resumeId, int jobSeekerProfileId, byte[] fileContent, string fileName, CancellationToken cancellationToken = default)
        {
            var text = await _textExtractor.ExtractTextAsync(fileContent, fileName, cancellationToken);

            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogInformation(
                    "Resume {ResumeId} ('{FileName}') produced no extractable text; AI skill parsing skipped.",
                    resumeId, fileName);
                return;
            }

            var parsed = await ParseResumeTextAsync(text, cancellationToken);

            await _skillProfileService.ReplaceAIExtractedSkillsAsync(jobSeekerProfileId, parsed.Skills, cancellationToken);

            _logger.LogInformation(
                "AI resume parsing completed for Resume {ResumeId}: {SkillCount} skill(s), {RoleCount} role(s) extracted.",
                resumeId, parsed.Skills.Count, parsed.Roles.Count);
        }

        private static string StripMarkdownFences(string content)
        {
            var trimmed = content.Trim();
            if (!trimmed.StartsWith("```"))
                return trimmed;

            var firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0)
                trimmed = trimmed[(firstNewline + 1)..];

            var closingFenceIndex = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (closingFenceIndex >= 0)
                trimmed = trimmed[..closingFenceIndex];

            return trimmed.Trim();
        }

        private static ParsedResumeDto? TryDeserialize(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<ParsedResumeDto>(json, JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
