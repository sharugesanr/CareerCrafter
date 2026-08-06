using Polly;
using Polly.Extensions.Http;

namespace CareerCrafter.AI.Infrastructure.Http
{
    /// <summary>
    /// Retry + circuit-breaker policies shared by every outbound AI provider call (Groq for chat
    /// completion, the configured embedding provider). Retries transient failures (5xx, timeouts,
    /// HttpRequestException, 429) with exponential backoff; the circuit breaker stops hammering a
    /// provider that is down. Provider-agnostic by design — nothing here is specific to any one
    /// vendor, so it applies unchanged no matter which LLM/embedding provider is configured.
    /// </summary>
    public static class AIHttpClientPolicies
    {
        public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int maxRetryAttempts)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(response => (int)response.StatusCode == 429)
                .WaitAndRetryAsync(
                    maxRetryAttempts,
                    attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));
        }

        public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(
            int failureThreshold,
            int durationOfBreakSeconds)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .CircuitBreakerAsync(
                    failureThreshold,
                    TimeSpan.FromSeconds(durationOfBreakSeconds));
        }
    }
}
