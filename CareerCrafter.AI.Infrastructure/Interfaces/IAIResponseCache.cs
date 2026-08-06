namespace CareerCrafter.AI.Infrastructure.Interfaces
{
    /// <summary>
    /// Caches AI provider responses so re-uploading the same resume or re-running the same
    /// query doesn't re-spend tokens (T28). Keying is the caller's responsibility — pair this
    /// with AIResponseCacheKeyBuilder to key on a stable hash of (template, version, input).
    /// </summary>
    public interface IAIResponseCache
    {
        bool TryGet(string cacheKey, out string? value);

        void Set(string cacheKey, string value, TimeSpan? ttl = null);
    }
}
