namespace CareerCrafter.AI.Infrastructure.Interfaces
{
    /// <summary>
    /// Resolves the configured embedding provider (EmbeddingProviderOptions:Provider) into a
    /// concrete IEmbeddingService. Adding a new provider means adding one branch here plus its
    /// own HttpClient-backed implementation — Phase 4/5 business logic depends only on
    /// IEmbeddingService and never sees this factory or which provider backs it.
    /// </summary>
    public interface IEmbeddingProviderFactory
    {
        IEmbeddingService Create();
    }
}
