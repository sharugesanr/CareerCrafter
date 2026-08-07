using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System.Collections.Generic;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Pure, in-memory match-score computation (Phase 5 / T41-T42) — no I/O, no LLM call, safe
    /// to run for every job in a candidate's recommendation list. Blends semantic similarity
    /// (embeddings), keyword overlap (explicit skill match), and a location bonus into one
    /// overall score, per the T12 in-app-cosine-similarity decision.
    /// </summary>
    public interface IMatchingService
    {
        MatchScoreBreakdownDto ComputeMatch(JobListing job, JobSeekerProfile profile, List<SkillProfile> candidateSkills);
    }
}
