using System;

namespace CareerCrafter.Core.DTOs
{
    /// <summary>
    /// A single structured skill entry returned to the client — one row per skill, combining
    /// the candidate's SkillProfile row with its resolved SkillTaxonomy name/category so the
    /// UI never has to look up the taxonomy separately.
    /// </summary>
    public class SkillProfileDto
    {
        public int SkillProfileId { get; set; }

        public string SkillName { get; set; } = string.Empty;

        public string? Category { get; set; }

        public string? ProficiencyLevel { get; set; }

        public decimal? YearsOfExperience { get; set; }

        /// <summary>"Manual" or "AIExtracted" — lets the UI label AI-derived entries distinctly.</summary>
        public string Source { get; set; } = "Manual";

        public DateTime? CreatedAt { get; set; }
    }

    /// <summary>Request body for a candidate manually adding a skill to their profile.</summary>
    public class AddSkillProfileDto
    {
        public string SkillName { get; set; } = string.Empty;

        public string? ProficiencyLevel { get; set; }

        public decimal? YearsOfExperience { get; set; }
    }

    /// <summary>Request body for updating an existing skill profile entry's proficiency/experience.</summary>
    public class UpdateSkillProfileDto
    {
        public string? ProficiencyLevel { get; set; }

        public decimal? YearsOfExperience { get; set; }
    }
}
