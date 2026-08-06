using CareerCrafter.AI.Infrastructure.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace CareerCrafter.AI.Infrastructure.Caching
{
    /// <summary>
    /// IMemoryCache-backed implementation of IAIResponseCache. In-process only — fine for a
    /// single-instance designathon deployment; swap for a distributed cache (Redis / Azure
    /// Cache for Redis) behind the same interface if this ever runs on more than one App
    /// Service instance.
    /// </summary>
    public class AIResponseCache : IAIResponseCache
    {
        private static readonly TimeSpan DefaultTtl = TimeSpan.FromHours(24);
        private readonly IMemoryCache _cache;

        public AIResponseCache(IMemoryCache cache)
        {
            _cache = cache;
        }

        public bool TryGet(string cacheKey, out string? value) => _cache.TryGetValue(cacheKey, out value);

        public void Set(string cacheKey, string value, TimeSpan? ttl = null)
        {
            _cache.Set(cacheKey, value, ttl ?? DefaultTtl);
        }
    }
}
