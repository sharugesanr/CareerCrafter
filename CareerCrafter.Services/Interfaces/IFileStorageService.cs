using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Abstraction over physical file storage. ResumeService and AdminService depend on this
    /// interface only, never on the local filesystem or a specific cloud SDK directly — so
    /// moving resume storage from local wwwroot to Azure Blob Storage is a DI registration
    /// change in Program.cs (see LocalFileStorageService / AzureBlobFileStorageService), not a
    /// change to any business logic.
    ///
    /// <paramref name="relativePath"/> parameters are storage-relative keys (e.g.
    /// "resumes/4_20260101120000_resume.pdf"), never absolute filesystem paths — the same
    /// value is meaningful to every provider (a path under wwwroot locally, a blob name in
    /// Azure) and is what gets persisted on the Resume entity's FilePath column.
    /// </summary>
    public interface IFileStorageService
    {
        Task<string> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default);

        Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default);

        Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
    }
}
