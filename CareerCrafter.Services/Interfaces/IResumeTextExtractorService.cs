using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Extracts plain text from an uploaded resume file so it can be handed to the AI
    /// resume-parsing pipeline (Phase 4 / T31). Pure managed libraries only (PdfPig, OpenXml) —
    /// no native dependencies, so this runs the same on the dev machine, CI, and Azure App
    /// Service without extra installs.
    /// </summary>
    public interface IResumeTextExtractorService
    {
        /// <summary>True if this file's extension can be parsed for text (currently .pdf, .docx).</summary>
        bool CanExtract(string fileName);

        /// <summary>
        /// Returns the extracted text, or null if the format is unsupported (e.g. legacy .doc)
        /// or extraction fails for any reason. Never throws — callers treat null as "skip AI
        /// parsing for this resume", not as an error.
        /// </summary>
        Task<string?> ExtractTextAsync(byte[] fileContent, string fileName, CancellationToken cancellationToken = default);
    }
}
