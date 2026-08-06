using CareerCrafter.Core.DTOs;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// AI Resume Understanding (Phase 4 / T31-T33) — turns raw resume text into structured
    /// skills/roles/seniority/certifications via the project's LLM provider (Groq, through
    /// IChatCompletionService), then hands the extracted skills to ISkillProfileService for
    /// taxonomy normalization and storage. Depends only on AI.Infrastructure's provider-agnostic
    /// interfaces — never on Groq's SDK or wire format directly.
    /// </summary>
    public interface IResumeParsingService
    {
        /// <summary>Calls the LLM to extract structured data from raw resume text. Cached per exact text.</summary>
        Task<ParsedResumeDto> ParseResumeTextAsync(string resumeText, CancellationToken cancellationToken = default);

        /// <summary>
        /// End-to-end pipeline for one resume: extract text -> parse with the LLM -> normalize
        /// and store skills. Never throws for "expected" skip conditions (unsupported file
        /// format, empty text) — those are logged and simply skipped. AI/provider failures do
        /// throw AIServiceException, which callers (ResumeService, the admin backfill job) catch
        /// so a parsing failure never blocks the resume upload itself.
        /// </summary>
        Task ProcessResumeAsync(int resumeId, int jobSeekerProfileId, byte[] fileContent, string fileName, CancellationToken cancellationToken = default);
    }
}
