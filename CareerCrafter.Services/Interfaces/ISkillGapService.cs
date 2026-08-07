using CareerCrafter.Core.Models;
using System.Collections.Generic;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>Computes a candidate's skill gap against a target job's required skills (Phase 7 / T55).</summary>
    public interface ISkillGapService
    {
        /// <summary>Required-skill names on the job that the candidate's current SkillProfile doesn't cover.</summary>
        List<string> ComputeGap(JobListing job, JobSeekerProfile profile, List<SkillProfile> candidateSkills);
    }
}
