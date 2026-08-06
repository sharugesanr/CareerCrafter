using CareerCrafter.AI.Infrastructure.Models;

namespace CareerCrafter.AI.Infrastructure.Interfaces
{
    /// <summary>
    /// Abstraction over the project's LLM provider (Groq, an OpenAI-compatible free-tier
    /// cloud API — see GroqChatCompletionService). Every AI feature service (resume parsing,
    /// explainability, career advisor, learning recommendations — Phases 4-7) depends on this
    /// interface, never on HttpClient or any vendor SDK directly, per Clean Architecture's
    /// dependency-inversion rule. The provider is replaceable by changing configuration and
    /// registering a different implementation in ServiceCollectionExtensions — nothing else
    /// in the codebase needs to change.
    /// </summary>
    public interface IChatCompletionService
    {
        /// <summary>
        /// Sends a system prompt plus conversation turns to the LLM and returns the completion.
        /// Retries and circuit-breaking are applied transparently by the underlying HttpClient
        /// (see AIHttpClientPolicies); callers only need to handle AIServiceException.
        /// </summary>
        Task<ChatCompletionResult> CompleteAsync(
            string systemPrompt,
            IReadOnlyList<ChatTurn> turns,
            CancellationToken cancellationToken = default);
    }
}
