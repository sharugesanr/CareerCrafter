using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.Core.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CareerCrafter.AI.Infrastructure.Services
{
    /// <summary>
    /// Reads EmbeddingProviderOptions:Provider and resolves the matching IEmbeddingService
    /// implementation. Today only "HuggingFace" is registered; supporting a new provider later
    /// (Azure OpenAI, OpenAI, etc.) means adding a new HttpClient-backed class plus one more
    /// case here — Phase 4/5 business logic never changes, since it only ever depends on
    /// IEmbeddingService.
    /// </summary>
    public class EmbeddingProviderFactory : IEmbeddingProviderFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly EmbeddingProviderOptions _options;

        public EmbeddingProviderFactory(IServiceProvider serviceProvider, IOptions<EmbeddingProviderOptions> options)
        {
            _serviceProvider = serviceProvider;
            _options = options.Value;
        }

        public IEmbeddingService Create()
        {
            return _options.Provider?.ToLowerInvariant() switch
            {
                "huggingface" or null or "" => _serviceProvider.GetRequiredService<HuggingFaceEmbeddingService>(),
                _ => throw new AIServiceException(
                    $"Unknown EmbeddingProvider:Provider '{_options.Provider}'. Supported providers: HuggingFace.")
            };
        }
    }
}
