namespace CareerCrafter.AI.Infrastructure.Configuration
{
    /// <summary>
    /// Bound from the "Groq" configuration section. ApiKey is left blank in appsettings.json and
    /// supplied via User Secrets (local) or Azure App Service Configuration / Key Vault
    /// (deployed) — same pattern as JwtSettings:SecretKey (see SECURITY-CONFIGURATION.md). Groq
    /// is this project's official LLM provider: a free-tier-friendly, OpenAI-compatible chat
    /// completions API, chosen because only Claude Chat (web) credentials were provided for this
    /// designathon — not Anthropic API keys — and the project must run on free cloud APIs only.
    /// </summary>
    public class GroqApiOptions
    {
        public const string SectionName = "Groq";

        public string ApiKey { get; set; } = string.Empty;

        public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1/";

        public string Model { get; set; } = "llama-3.3-70b-versatile";

        public int MaxTokens { get; set; } = 2048;

        public int TimeoutSeconds { get; set; } = 30;

        public int MaxRetryAttempts { get; set; } = 3;

        public int CircuitBreakerFailureThreshold { get; set; } = 5;

        public int CircuitBreakerDurationOfBreakSeconds { get; set; } = 30;
    }
}
