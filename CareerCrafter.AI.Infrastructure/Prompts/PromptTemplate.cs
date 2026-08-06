namespace CareerCrafter.AI.Infrastructure.Prompts
{
    /// <summary>
    /// A versioned system prompt for one AI feature. Bumping Version when wording changes lets
    /// cached responses and logged LLM calls (Phase 9 / T65) be correlated back to the exact
    /// prompt that produced them.
    /// </summary>
    public class PromptTemplate
    {
        public PromptTemplate(string key, int version, string systemPrompt)
        {
            Key = key;
            Version = version;
            SystemPrompt = systemPrompt;
        }

        public string Key { get; }

        public int Version { get; }

        public string SystemPrompt { get; }
    }
}
