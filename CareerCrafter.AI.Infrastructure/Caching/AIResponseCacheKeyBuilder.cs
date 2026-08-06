using System.Security.Cryptography;
using System.Text;

namespace CareerCrafter.AI.Infrastructure.Caching
{
    /// <summary>Builds a stable cache key from a prompt template + its input, so identical requests hit the cache.</summary>
    public static class AIResponseCacheKeyBuilder
    {
        public static string Build(string templateKey, int templateVersion, string input)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{templateKey}:v{templateVersion}:{input}"));
            return $"{templateKey}:v{templateVersion}:{Convert.ToHexString(hash)}";
        }
    }
}
