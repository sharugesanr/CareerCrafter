namespace CareerCrafter.AI.Infrastructure.Interfaces
{
    /// <summary>
    /// Abstraction over the embeddings provider — resolved at startup by
    /// EmbeddingProviderFactory based on EmbeddingProvider:Provider in configuration
    /// (HuggingFace's free Inference API today — see HuggingFaceEmbeddingService). Returns the
    /// raw vector; callers (Phase 5 matching services) decide how to serialize it for storage —
    /// this codebase stores it as JSON text (Phase 2 / T12 decision). Swapping providers later
    /// is a configuration change plus a new IEmbeddingService implementation, never a change to
    /// any caller of this interface.
    /// </summary>
    public interface IEmbeddingService
    {
        Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    }
}
