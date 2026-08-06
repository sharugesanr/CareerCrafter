using Azure.Storage.Blobs;
using CareerCrafter.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Implementations
{
    /// <summary>
    /// IFileStorageService backed by Azure Blob Storage. Activated by setting
    /// "FileStorage:Provider" to "AzureBlob" and supplying
    /// "FileStorage:AzureBlob:ConnectionString" (+ optionally "ContainerName", default
    /// "resumes") in configuration — Azure App Service Configuration or Key Vault in
    /// production, user-secrets locally. Never appsettings.json (see SECURITY-CONFIGURATION.md).
    /// </summary>
    public class AzureBlobFileStorageService : IFileStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public AzureBlobFileStorageService(IConfiguration configuration)
        {
            var connectionString = configuration["FileStorage:AzureBlob:ConnectionString"];
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "FileStorage:AzureBlob:ConnectionString is not configured, but FileStorage:Provider " +
                    "is set to 'AzureBlob'. Set the connection string via Azure App Service Configuration " +
                    "or Key Vault (see SECURITY-CONFIGURATION.md), or switch FileStorage:Provider back to 'Local'.");
            }

            var containerName = configuration["FileStorage:AzureBlob:ContainerName"];
            if (string.IsNullOrWhiteSpace(containerName))
                containerName = "resumes";

            _containerClient = new BlobContainerClient(connectionString, containerName);
            _containerClient.CreateIfNotExists();
        }

        public async Task<string> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
        {
            var blobClient = _containerClient.GetBlobClient(relativePath);
            await blobClient.UploadAsync(content, overwrite: true, cancellationToken);
            return relativePath;
        }

        public async Task<byte[]> ReadAllBytesAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var blobClient = _containerClient.GetBlobClient(relativePath);
            var download = await blobClient.DownloadContentAsync(cancellationToken);
            return download.Value.Content.ToArray();
        }

        public async Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var blobClient = _containerClient.GetBlobClient(relativePath);
            var response = await blobClient.ExistsAsync(cancellationToken);
            return response.Value;
        }

        public async Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            var blobClient = _containerClient.GetBlobClient(relativePath);
            await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
        }
    }
}
