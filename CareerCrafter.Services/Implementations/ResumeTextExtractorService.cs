using CareerCrafter.Services.Interfaces;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UglyToad.PdfPig;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// Text extraction for resume files. ".pdf" uses PdfPig, ".docx" uses OpenXml SDK — both
    /// pure managed libraries, no native dependencies (needed since the dev machine has no
    /// spare resources for anything heavier). Legacy ".doc" (binary OLE format) is deliberately
    /// unsupported: parsing it reliably needs a native/COM dependency this project avoids, so
    /// resumes uploaded as .doc simply skip AI parsing — the upload itself still succeeds.
    /// </summary>
    public class ResumeTextExtractorService : IResumeTextExtractorService
    {
        private readonly ILogger<ResumeTextExtractorService> _logger;

        private static readonly string[] SupportedExtensions = { ".pdf", ".docx" };

        public ResumeTextExtractorService(ILogger<ResumeTextExtractorService> logger)
        {
            _logger = logger;
        }

        public bool CanExtract(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return Array.IndexOf(SupportedExtensions, extension) >= 0;
        }

        public Task<string?> ExtractTextAsync(byte[] fileContent, string fileName, CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            try
            {
                return extension switch
                {
                    ".pdf" => Task.FromResult<string?>(ExtractFromPdf(fileContent)),
                    ".docx" => Task.FromResult<string?>(ExtractFromDocx(fileContent)),
                    _ => LogUnsupportedAndReturnNull(fileName)
                };
            }
            catch (Exception ex)
            {
                // Extraction failures must never break the upload flow — log and skip AI
                // parsing for this resume rather than propagating.
                _logger.LogWarning(ex, "Resume text extraction failed for '{FileName}'; AI parsing will be skipped.", fileName);
                return Task.FromResult<string?>(null);
            }
        }

        private Task<string?> LogUnsupportedAndReturnNull(string fileName)
        {
            _logger.LogInformation(
                "Resume '{FileName}' has an unsupported extension for AI text extraction (only .pdf and .docx are supported); AI parsing will be skipped.",
                fileName);
            return Task.FromResult<string?>(null);
        }

        private static string? ExtractFromPdf(byte[] fileContent)
        {
            using var stream = new MemoryStream(fileContent);
            using var document = PdfDocument.Open(stream);

            var sb = new StringBuilder();
            foreach (var page in document.GetPages())
            {
                sb.AppendLine(page.Text);
            }

            var text = sb.ToString().Trim();
            return text.Length == 0 ? null : text;
        }

        private static string? ExtractFromDocx(byte[] fileContent)
        {
            using var stream = new MemoryStream(fileContent);
            using var wordDocument = WordprocessingDocument.Open(stream, false);

            var body = wordDocument.MainDocumentPart?.Document?.Body;
            var text = body?.InnerText?.Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }
    }
}
