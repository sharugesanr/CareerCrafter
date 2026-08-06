using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// Default IFileStorageService, backed by the local filesystem under wwwroot. This is the
    /// active provider unless "FileStorage:Provider" is set to "AzureBlob" in configuration
    /// (see Program.cs) — it preserves CareerCrafter's original wwwroot/resumes behavior exactly.
    /// </summary>
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _rootPath;

        public LocalFileStorageService(IWebHostEnvironment environment)
        {
            _rootPath = environment.WebRootPath;
        }

        public async Task<string> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.Combine(_rootPath, relativePath);
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await content.CopyToAsync(fileStream, cancellationToken);
            }

            return relativePath;
        }

        public Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.Combine(_rootPath, relativePath);
            return File.ReadAllBytesAsync(fullPath, cancellationToken);
        }

        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.Combine(_rootPath, relativePath);
            return Task.FromResult(File.Exists(fullPath));
        }

        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var fullPath = Path.Combine(_rootPath, relativePath);
            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Task.CompletedTask;
        }
    }
}
