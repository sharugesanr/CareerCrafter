using CareerCrafter.Core.DTOs;
using CareerCrafter.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Turns a quantitative match score breakdown into a human-readable rationale (Phase 5 /
    /// T44) via the project's LLM provider (Groq, through IChatCompletionService). Throws
    /// AIServiceException on failure — callers (IMatchResultService) catch it and fall back to
    /// a deterministic, template-based summary so a Groq outage never blocks matching.
    /// </summary>
    public interface IExplainabilityService
    {
        Task<string> GenerateExplanationAsync(JobListing job, MatchScoreBreakdownDto breakdown, CancellationToken cancellationToken = default);
    }
}
