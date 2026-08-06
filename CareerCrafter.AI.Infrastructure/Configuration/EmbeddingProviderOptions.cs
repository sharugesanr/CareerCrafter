namespace CareerCrafter.AI.Infrastructure.Configuration
{
    /// <summary>
    /// Bound from the "EmbeddingProvider" configuration section. "Provider" selects which
    /// IEmbeddingService implementation EmbeddingProviderFactory resolves at startup — only
    /// "HuggingFace" is wired up today (the free HuggingFace Inference API), but the shared
    /// ApiKey/BaseUrl/Model/timeout/retry fields below are generic enough to cover most
    /// REST-based embedding providers added later (Azure OpenAI, OpenAI, etc.) without changing
    /// this options class or any business-logic code — only a new factory branch + new class.
    /// </summary>
    public class EmbeddingProviderOptions
    {
        public const string SectionName = "EmbeddingProvider";

        /// <summary>Which IEmbeddingService implementation to use. Currently supported: "HuggingFace".</summary>
        public string Provider { get; set; } = "HuggingFace";

        public string ApiKey { get; set; } = string.Empty;

        public string BaseUrl { get; set; } = "https://api-inference.huggingface.co";

        public string Model { get; set; } = "sentence-transformers/all-MiniLM-L6-v2";

        public int TimeoutSeconds { get; set; } = 20;

        public int MaxRetryAttempts { get; set; } = 3;
    }
}
