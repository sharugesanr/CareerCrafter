using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{

    public class JobSeekerProfile
    {
        public int JobSeekerProfileId { get; set; }

        public int UserId { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Location { get; set; }

        public string? Summary { get; set; }

        public string? Skills { get; set; }

        /// <summary>
        /// True for candidates who are existing employees, so Internal Mobility
        /// (Phase 7) can scope matching to internal-only listings. Defaults to false.
        /// </summary>
        public bool? IsInternalEmployee { get; set; }

        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

        public virtual ICollection<Education> Educations { get; set; } = new List<Education>();

        public virtual ICollection<Experience> Experiences { get; set; } = new List<Experience>();

        public virtual ICollection<Resume> Resumes { get; set; } = new List<Resume>();

        public virtual ICollection<SkillProfile> SkillProfiles { get; set; } = new List<SkillProfile>();

        public virtual ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();

        public virtual ICollection<LearningRecommendation> LearningRecommendations { get; set; } = new List<LearningRecommendation>();

        public virtual User User { get; set; } = null!;
    }
}