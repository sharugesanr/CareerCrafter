using System.Net.Http.Headers;
using CareerCrafter.AI.Infrastructure.Caching;
using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Http;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.AI.Infrastructure.Prompts;
using CareerCrafter.AI.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CareerCrafter.AI.Infrastructure
{
    /// <summary>
    /// Single entry point for wiring the AI plumbing into the API's DI container — Program.cs
    /// calls builder.Services.AddAIInfrastructure(builder.Configuration) once.
    ///
    /// Official LLM provider: Groq (free-tier-friendly, OpenAI-compatible chat completions API).
    /// Embeddings: resolved through EmbeddingProviderFactory based on
    /// EmbeddingProvider:Provider in configuration — HuggingFace's free Inference API today,
    /// swappable for another provider later without touching business logic. Nothing in this
    /// project depends on Anthropic, Voyage AI, or any local/Ollama model.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        public const string GroqHttpClientName = "GroqApi";
        public const string HuggingFaceHttpClientName = "HuggingFaceEmbeddingApi";

        public static IServiceCollection AddAIInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<GroqApiOptions>()
                .Bind(configuration.GetSection(GroqApiOptions.SectionName));

            services.AddOptions<EmbeddingProviderOptions>()
                .Bind(configuration.GetSection(EmbeddingProviderOptions.SectionName));

            // Groq — official LLM provider (T23/T24).
            services.AddHttpClient<IChatCompletionService, GroqChatCompletionService>(GroqHttpClientName)
                .ConfigureHttpClient((sp, client) =>
                {
                    var options = sp.GetRequiredService<IOptions<GroqApiOptions>>().Value;
                    client.BaseAddress = new Uri(options.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var options = sp.GetRequiredService<IOptions<GroqApiOptions>>().Value;
                    return AIHttpClientPolicies.GetRetryPolicy(options.MaxRetryAttempts);
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var options = sp.GetRequiredService<IOptions<GroqApiOptions>>().Value;
                    return AIHttpClientPolicies.GetCircuitBreakerPolicy(
                        options.CircuitBreakerFailureThreshold,
                        options.CircuitBreakerDurationOfBreakSeconds);
                });

            // Embeddings — provider-agnostic. HuggingFaceEmbeddingService is registered as a
            // concrete type; EmbeddingProviderFactory decides which implementation backs
            // IEmbeddingService based on configuration, so adding a second provider later is a
            // new class + one new factory branch, never a change to callers.
            services.AddHttpClient<HuggingFaceEmbeddingService>(HuggingFaceHttpClientName)
                .ConfigureHttpClient((sp, client) =>
                {
                    var options = sp.GetRequiredService<IOptions<EmbeddingProviderOptions>>().Value;
                    client.BaseAddress = new Uri(options.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var options = sp.GetRequiredService<IOptions<EmbeddingProviderOptions>>().Value;
                    return AIHttpClientPolicies.GetRetryPolicy(options.MaxRetryAttempts);
                });

            services.AddScoped<IEmbeddingProviderFactory, EmbeddingProviderFactory>();
            services.AddScoped<IEmbeddingService>(sp => sp.GetRequiredService<IEmbeddingProviderFactory>().Create());

            services.AddMemoryCache();
            services.AddSingleton<IAIResponseCache, AIResponseCache>();
            services.AddSingleton<IPromptTemplateProvider, PromptTemplateProvider>();

            return services;
        }
    }
}
