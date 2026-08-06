using CareerCrafter.AI.Infrastructure.Interfaces;

namespace CareerCrafter.AI.Infrastructure.Prompts
{
    /// <summary>
    /// In-memory registry of versioned prompt templates, one per feature key in
    /// PromptTemplateKeys. Each feature's Phase 4-7 service reads its template from here rather
    /// than inlining prompt text, so wording changes happen in one place and stay versioned.
    /// The wording below is a starting point — each phase refines its own template once that
    /// feature's exact input/output shape is finalized.
    /// </summary>
    public class PromptTemplateProvider : IPromptTemplateProvider
    {
        private static readonly Dictionary<string, PromptTemplate> Templates = new()
        {
            [PromptTemplateKeys.ResumeParsing] = new PromptTemplate(
                PromptTemplateKeys.ResumeParsing,
                version: 1,
                systemPrompt:
                    "You are a resume-parsing assistant for an enterprise talent marketplace. " +
                    "Extract structured skills, roles, seniority, and certifications from the " +
                    "candidate's resume text. Respond with strict JSON only, no commentary."),

            [PromptTemplateKeys.SkillNormalization] = new PromptTemplate(
                PromptTemplateKeys.SkillNormalization,
                version: 1,
                systemPrompt:
                    "You normalize free-text skill names to a canonical taxonomy entry when a " +
                    "confident match exists, and flag skills that have no canonical match yet. " +
                    "Respond with strict JSON only, no commentary."),

            [PromptTemplateKeys.MatchExplanation] = new PromptTemplate(
                PromptTemplateKeys.MatchExplanation,
                version: 1,
                systemPrompt:
                    "You explain, in plain language, why a candidate's profile matches (or does " +
                    "not match) a job listing. Reference specific skills that matched or were " +
                    "missing, and how they were weighted. Be concise and factual — do not " +
                    "invent qualifications not present in the provided data."),

            [PromptTemplateKeys.CareerAdvisor] = new PromptTemplate(
                PromptTemplateKeys.CareerAdvisor,
                version: 1,
                systemPrompt:
                    "You are TalentSphere's Career Advisor. Answer questions strictly about the " +
                    "user's career growth, skills, and internal opportunities using the context " +
                    "provided. Politely decline unrelated requests and never give legal, " +
                    "medical, or financial advice."),

            [PromptTemplateKeys.LearningRecommendationRationale] = new PromptTemplate(
                PromptTemplateKeys.LearningRecommendationRationale,
                version: 1,
                systemPrompt:
                    "You recommend learning resources to close a specific candidate's skill gap " +
                    "and explain, in one or two sentences, why each resource was chosen. Base " +
                    "the rationale only on the skill gap and resource metadata provided."),
        };

        public PromptTemplate Get(string key)
        {
            if (!Templates.TryGetValue(key, out var template))
            {
                throw new KeyNotFoundException($"No prompt template registered for key '{key}'.");
            }

            return template;
        }
    }
}
