using CareerCrafter.AI.Infrastructure.Prompts;

namespace CareerCrafter.AI.Infrastructure.Interfaces
{
    /// <summary>Looks up versioned prompt templates by feature key (see PromptTemplateKeys).</summary>
    public interface IPromptTemplateProvider
    {
        PromptTemplate Get(string key);
    }
}
