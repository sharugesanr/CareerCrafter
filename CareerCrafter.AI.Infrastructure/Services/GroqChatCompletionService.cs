using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.Core.Exceptions;
using Microsoft.Extensions.Options;

namespace CareerCrafter.AI.Infrastructure.Services
{
    /// <summary>
    /// IChatCompletionService implementation calling Groq's OpenAI-compatible chat completions
    /// API (POST {BaseUrl}/chat/completions). Groq is this project's official LLM provider — a
    /// free-tier-friendly cloud API, chosen because only Claude Chat (web) credentials were
    /// provided for this designathon, not Anthropic API keys, and no paid provider is
    /// acceptable. The HttpClient injected here is configured in ServiceCollectionExtensions
    /// with the base address, auth header, and the Polly retry/circuit-breaker policies from
    /// AIHttpClientPolicies — this class only has to worry about request/response shape.
    /// </summary>
    public class GroqChatCompletionService : IChatCompletionService
    {
        private readonly HttpClient _httpClient;
        private readonly GroqApiOptions _options;

        public GroqChatCompletionService(HttpClient httpClient, IOptions<GroqApiOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<ChatCompletionResult> CompleteAsync(
            string systemPrompt,
            IReadOnlyList<ChatTurn> turns,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                throw new AIServiceException(
                    "Groq:ApiKey is not configured. Set it via User Secrets locally or Azure App " +
                    "Service configuration/Key Vault when deployed.");
            }

            var messages = new List<GroqMessage> { new() { Role = "system", Content = systemPrompt } };
            messages.AddRange(turns.Select(t => new GroqMessage { Role = t.Role, Content = t.Content }));

            var request = new GroqChatCompletionRequest
            {
                Model = _options.Model,
                MaxTokens = _options.MaxTokens,
                Messages = messages.ToArray()
            };

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsJsonAsync("chat/completions", request, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new AIServiceException("Failed to reach the Groq API.", ex);
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new AIServiceException(
                    $"Groq API returned {(int)response.StatusCode} {response.StatusCode}: {errorBody}");
            }

            var payload = await response.Content.ReadFromJsonAsync<GroqChatCompletionResponse>(cancellationToken: cancellationToken)
                ?? throw new AIServiceException("Groq API returned an empty response body.");

            var choice = payload.Choices?.FirstOrDefault();
            if (choice?.Message?.Content is null)
            {
                throw new AIServiceException("Groq API response contained no message content.");
            }

            return new ChatCompletionResult
            {
                Content = choice.Message.Content,
                StopReason = choice.FinishReason ?? string.Empty,
                InputTokens = payload.Usage?.PromptTokens ?? 0,
                OutputTokens = payload.Usage?.CompletionTokens ?? 0
            };
        }

        // Wire-format DTOs, private to this class — callers only ever see ChatCompletionResult.
        private class GroqChatCompletionRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = string.Empty;

            [JsonPropertyName("max_tokens")]
            public int MaxTokens { get; set; }

            [JsonPropertyName("messages")]
            public GroqMessage[] Messages { get; set; } = Array.Empty<GroqMessage>();
        }

        private class GroqMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = string.Empty;

            [JsonPropertyName("content")]
            public string Content { get; set; } = string.Empty;
        }

        private class GroqChatCompletionResponse
        {
            [JsonPropertyName("choices")]
            public List<GroqChoice>? Choices { get; set; }

            [JsonPropertyName("usage")]
            public GroqUsage? Usage { get; set; }
        }

        private class GroqChoice
        {
            [JsonPropertyName("message")]
            public GroqResponseMessage? Message { get; set; }

            [JsonPropertyName("finish_reason")]
            public string? FinishReason { get; set; }
        }

        private class GroqResponseMessage
        {
            [JsonPropertyName("content")]
            public string? Content { get; set; }
        }

        private class GroqUsage
        {
            [JsonPropertyName("prompt_tokens")]
            public int PromptTokens { get; set; }

            [JsonPropertyName("completion_tokens")]
            public int CompletionTokens { get; set; }
        }
    }
}
