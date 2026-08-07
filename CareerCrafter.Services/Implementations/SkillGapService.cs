using CareerCrafter.Core.Models;
using CareerCrafter.Services.Interfaces;
using System.Collections.Generic;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// Phase 7 / T55. Deliberately delegates to <see cref="IMatchingService"/> rather than
    /// re-parsing/re-diffing required-vs-candidate skills itself: MatchingService (Phase 5 /
    /// T41-T42) already computes exactly this list as MatchScoreBreakdownDto.MissingSkills, so a
    /// second implementation here would just be the same logic duplicated and liable to drift.
    /// </summary>
    public class SkillGapService : ISkillGapService
    {
        private readonly IMatchingService _matchingService;

        public SkillGapService(IMatchingService matchingService)
        {
            _matchingService = matchingService;
        }

        public List<string> ComputeGap(JobListing job, JobSeekerProfile profile, List<SkillProfile> candidateSkills)
        {
            var breakdown = _matchingService.ComputeMatch(job, profile, candidateSkills);
            return breakdown.MissingSkills;
        }
    }
}
