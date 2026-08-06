namespace CareerCrafter.AI.Infrastructure.Prompts
{
    /// <summary>Feature keys for IPromptTemplateProvider.Get, one per AI capability (Phases 4-7).</summary>
    public static class PromptTemplateKeys
    {
        public const string ResumeParsing = "ResumeParsing";
        public const string SkillNormalization = "SkillNormalization";
        public const string MatchExplanation = "MatchExplanation";
        public const string CareerAdvisor = "CareerAdvisor";
        public const string LearningRecommendationRationale = "LearningRecommendationRationale";
    }
}
