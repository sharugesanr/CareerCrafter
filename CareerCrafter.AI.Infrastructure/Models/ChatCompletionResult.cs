namespace CareerCrafter.AI.Infrastructure.Models
{
    /// <summary>
    /// Vendor-agnostic result of a chat completion call, so callers never touch Anthropic's raw
    /// JSON response shape directly.
    /// </summary>
    public class ChatCompletionResult
    {
        public string Content { get; set; } = string.Empty;

        public string StopReason { get; set; } = string.Empty;

        public int InputTokens { get; set; }

        public int OutputTokens { get; set; }
    }
}
