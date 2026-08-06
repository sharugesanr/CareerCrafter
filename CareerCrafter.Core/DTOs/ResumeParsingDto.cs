using System.Collections.Generic;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// Structured output of the AI resume-parsing pipeline (Phase 4 / T31-T32) — deserialized
    /// directly from the LLM's JSON response. Vendor-agnostic: nothing here is specific to Groq
    /// or any particular model.
    /// </summary>
    public class ParsedResumeDto
    {
        public List<ParsedSkillDto> Skills { get; set; } = new();

        public List<string> Roles { get; set; } = new();

        public string? SeniorityLevel { get; set; }

        public List<string> Certifications { get; set; } = new();
    }

    /// <summary>One skill as extracted by the AI parser, before taxonomy normalization.</summary>
    public class ParsedSkillDto
    {
        public string SkillName { get; set; } = string.Empty;

        public string? ProficiencyLevel { get; set; }

        public decimal? YearsOfExperience { get; set; }
    }
}
