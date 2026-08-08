using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.AI.Infrastructure.Prompts;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Exceptions;
using CareerCrafter.Core.Models;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// Phase 7 / T58-T59. Unlike ExplainabilityService/ResumeParsingService, replies here are
    /// intentionally never cached via IAIResponseCache — each turn's input is the full
    /// conversation history plus a fresh user message, so an identical cache key essentially
    /// never recurs, and caching a chat reply risks replaying a stale answer into a live thread.
    /// </summary>
    public class CareerAdvisorService : ICareerAdvisorService
    {
        private readonly IChatRepository _chatRepo;
        private readonly IJobSeekerRepository _jobSeekerRepo;
        private readonly ISkillProfileRepository _skillProfileRepo;
        private readonly IEmployeeOrganizationRepository _employeeOrganizationRepo;
        private readonly IChatCompletionService _chatCompletionService;
        private readonly IPromptTemplateProvider _promptTemplateProvider;
        private readonly ILogger<CareerAdvisorService> _logger;

        // Bounds how much prior conversation is replayed to the LLM each turn — enough for
        // coherent context, small enough to keep token usage and Groq free-tier latency predictable.
        private const int MaxHistoryMessages = 20;
        private const int TitleMaxLength = 80;

        // A chat feature has to always "say something" back to the user even when the AI
        // provider fails, rather than surfacing a raw 502 mid-conversation — so failures here are
        // caught and turned into a persisted, in-band assistant reply instead of an AIServiceException.
        private const string FallbackReply = "I'm temporarily unable to respond — please try again in a moment.";

        public CareerAdvisorService(
            IChatRepository chatRepo,
            IJobSeekerRepository jobSeekerRepo,
            ISkillProfileRepository skillProfileRepo,
            IEmployeeOrganizationRepository employeeOrganizationRepo,
            IChatCompletionService chatCompletionService,
            IPromptTemplateProvider promptTemplateProvider,
            ILogger<CareerAdvisorService> logger)
        {
            _chatRepo = chatRepo;
            _jobSeekerRepo = jobSeekerRepo;
            _skillProfileRepo = skillProfileRepo;
            _employeeOrganizationRepo = employeeOrganizationRepo;
            _chatCompletionService = chatCompletionService;
            _promptTemplateProvider = promptTemplateProvider;
            _logger = logger;
        }

        public async Task<ChatExchangeDto> SendMessageAsync(int userId, string message, CancellationToken cancellationToken = default)
        {
            var session = await _chatRepo.GetSessionByUserIdAsync(userId);
            if (session == null)
            {
                session = new ChatSession
                {
                    UserId = userId,
                    Title = BuildTitle(message),
                    StartedAt = DateTime.UtcNow,
                    LastMessageAt = DateTime.UtcNow
                };
                await _chatRepo.AddSessionAsync(session);
                await _chatRepo.SaveChangesAsync(); // assigns ChatSessionId, needed for the history query below
            }

            var history = await _chatRepo.GetMessagesBySessionIdAsync(session.ChatSessionId);
            var recentHistory = history.Count > MaxHistoryMessages
                ? history.Skip(history.Count - MaxHistoryMessages).ToList()
                : history;

            var turns = recentHistory
                .Select(m => new ChatTurn(m.Sender == "Assistant" ? "assistant" : "user", m.Content))
                .ToList();
            turns.Add(new ChatTurn("user", message));

            var systemPrompt = await BuildSystemPromptAsync(userId);

            string reply;
            try
            {
                var result = await _chatCompletionService.CompleteAsync(systemPrompt, turns, cancellationToken);
                reply = string.IsNullOrWhiteSpace(result.Content) ? FallbackReply : result.Content.Trim();
            }
            catch (AIServiceException ex)
            {
                _logger.LogWarning(ex, "Career Advisor AI call failed for User {UserId}; returning a fallback reply.", userId);
                reply = FallbackReply;
            }

            var userMessage = new ChatMessage { Sender = "User", Content = message, SentAt = DateTime.UtcNow, ChatSession = session };
            var assistantMessage = new ChatMessage { Sender = "Assistant", Content = reply, SentAt = DateTime.UtcNow, ChatSession = session };

            await _chatRepo.AddMessageAsync(userMessage);
            await _chatRepo.AddMessageAsync(assistantMessage);

            session.LastMessageAt = DateTime.UtcNow;
            await _chatRepo.UpdateSessionAsync(session);

            await _chatRepo.SaveChangesAsync();

            return new ChatExchangeDto
            {
                UserMessage = MapToDto(userMessage),
                AssistantMessage = MapToDto(assistantMessage)
            };
        }

        public async Task<List<ChatMessageDto>> GetHistoryAsync(int userId)
        {
            var session = await _chatRepo.GetSessionByUserIdAsync(userId);
            if (session == null)
                return new List<ChatMessageDto>();

            var messages = await _chatRepo.GetMessagesBySessionIdAsync(session.ChatSessionId);
            return messages.Select(MapToDto).ToList();
        }

        private async Task<string> BuildSystemPromptAsync(int userId)
        {
            var template = _promptTemplateProvider.Get(PromptTemplateKeys.CareerAdvisor);

            var profile = await _jobSeekerRepo.GetProfileByUserIdAsync(userId);
            if (profile == null)
                return template.SystemPrompt;

            var skills = await _skillProfileRepo.GetByJobSeekerProfileIdAsync(profile.JobSeekerProfileId);
            var skillNames = skills
                .Select(s => s.SkillTaxonomy?.SkillName ?? s.SkillNameRaw)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Phase 8 fix: internal-employee status now comes from the real EmployeeOrganization
            // relationship (an Approved row means the candidate is a verified internal employee of
            // that organization), not the removed JobSeekerProfile.IsInternalEmployee boolean.
            var approvedOrganizationId = await _employeeOrganizationRepo.GetApprovedOrganizationIdAsync(profile.JobSeekerProfileId);

            var context =
                $"\n\nCandidate context — location: {profile.Location ?? "unknown"}; " +
                $"internal employee: {(approvedOrganizationId.HasValue ? "yes" : "no")}; " +
                $"known skills: {(skillNames.Count > 0 ? string.Join(", ", skillNames) : "none on file yet")}. " +
                "Use this only as background — don't repeat it verbatim unless it's relevant to the question.";

            return template.SystemPrompt + context;
        }

        private static string BuildTitle(string firstMessage)
        {
            var trimmed = firstMessage.Trim();
            return trimmed.Length > TitleMaxLength ? trimmed[..TitleMaxLength] : trimmed;
        }

        private static ChatMessageDto MapToDto(ChatMessage message)
        {
            return new ChatMessageDto
            {
                ChatMessageId = message.ChatMessageId,
                Sender = message.Sender,
                Content = message.Content,
                SentAt = message.SentAt
            };
        }
    }
}
