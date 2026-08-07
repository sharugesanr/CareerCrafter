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
        /// DEPRECATED as of the Enterprise Architecture Refactor. Internal-employee status is no
        /// longer a boolean — it is the relationship expressed by <see cref="EmployeeOrganization"/>
        /// (which organization, which employer hired them, approval status). This column is kept
        /// only so existing call sites keep compiling during the phased migration; it will be
        /// removed once every reader/writer has moved onto <see cref="EmployeeOrganizations"/>.
        /// Do not read/write this for any new code.
        /// </summary>
        public bool? IsInternalEmployee { get; set; }

        public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

        public virtual ICollection<Education> Educations { get; set; } = new List<Education>();

        public virtual ICollection<Experience> Experiences { get; set; } = new List<Experience>();

        public virtual ICollection<Resume> Resumes { get; set; } = new List<Resume>();

        public virtual ICollection<SkillProfile> SkillProfiles { get; set; } = new List<SkillProfile>();

        public virtual ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();

        public virtual ICollection<LearningRecommendation> LearningRecommendations { get; set; } = new List<LearningRecommendation>();

        /// <summary>
        /// This candidate's internal-employee membership history/requests. At most one row may
        /// have Status = "Approved" at any time (enforced by a filtered unique index) — that row,
        /// if present, is this candidate's current organization.
        /// </summary>
        public virtual ICollection<EmployeeOrganization> EmployeeOrganizations { get; set; } = new List<EmployeeOrganization>();

        public virtual User User { get; set; } = null!;
    }
}