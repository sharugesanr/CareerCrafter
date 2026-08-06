using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http.Json;
using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Interfaces;
using CareerCrafter.Core.Exceptions;
using Microsoft.Extensions.Options;

namespace CareerCrafter.AI.Infrastructure.Services
{
    /// <summary>
    /// IEmbeddingService implementation calling the free HuggingFace Inference API's
    /// feature-extraction endpoint (POST {BaseUrl}/pipeline/feature-extraction/{model}). This is
    /// one interchangeable provider behind IEmbeddingService — EmbeddingProviderFactory decides
    /// this class gets used, based on EmbeddingProvider:Provider in configuration. Swapping to
    /// another free/paid provider later means adding one new class + one new factory branch,
    /// never touching Phase 4/5 callers.
    /// </summary>
    public class HuggingFaceEmbeddingService : IEmbeddingService
    {
        private readonly HttpClient _httpClient;
        private readonly EmbeddingProviderOptions _options;

        public HuggingFaceEmbeddingService(HttpClient httpClient, IOptions<EmbeddingProviderOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                throw new AIServiceException(
                    "EmbeddingProvider:ApiKey is not configured. Set it via User Secrets locally or " +
                    "Azure App Service configuration/Key Vault when deployed.");
            }

            var request = new HuggingFaceEmbeddingRequest
            {
                Inputs = text,
                Options = new HuggingFaceRequestOptions { WaitForModel = true }
            };

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsJsonAsync(
                    $"pipeline/feature-extraction/{_options.Model}", request, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new AIServiceException("Failed to reach the HuggingFace Inference API.", ex);
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new AIServiceException(
                    $"HuggingFace Inference API returned {(int)response.StatusCode} {response.StatusCode}: {errorBody}");
            }

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            return ParseEmbedding(document.RootElement);
        }

        /// <summary>
        /// HuggingFace's feature-extraction output shape varies by model: some return one flat
        /// sentence vector, others return one vector per token. When it's per-token, mean-pool
        /// across tokens into a single sentence-level vector so callers always get one float[].
        /// </summary>
        private static float[] ParseEmbedding(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            {
                throw new AIServiceException(
                    "HuggingFace Inference API returned an empty or unexpected embedding shape.");
            }

            var first = root[0];

            // Flat vector: [0.1, 0.2, ...]
            if (first.ValueKind == JsonValueKind.Number)
            {
                return root.EnumerateArray().Select(e => e.GetSingle()).ToArray();
            }

            // Per-token vectors: [[0.1, 0.2, ...], [0.3, 0.4, ...], ...] — mean-pool them.
            if (first.ValueKind == JsonValueKind.Array)
            {
                var tokenVectors = root.EnumerateArray()
                    .Select(token => token.EnumerateArray().Select(e => e.GetSingle()).ToArray())
                    .ToList();

                var dimensions = tokenVectors[0].Length;
                var pooled = new float[dimensions];
                foreach (var vector in tokenVectors)
                {
                    for (var i = 0; i < dimensions; i++)
                    {
                        pooled[i] += vector[i];
                    }
                }
                for (var i = 0; i < dimensions; i++)
                {
                    pooled[i] /= tokenVectors.Count;
                }
                return pooled;
            }

            throw new AIServiceException("HuggingFace Inference API returned an unrecognized embedding shape.");
        }

        private class HuggingFaceEmbeddingRequest
        {
            [JsonPropertyName("inputs")]
            public string Inputs { get; set; } = string.Empty;

            [JsonPropertyName("options")]
            public HuggingFaceRequestOptions? Options { get; set; }
        }

        private class HuggingFaceRequestOptions
        {
            [JsonPropertyName("wait_for_model")]
            public bool WaitForModel { get; set; }
        }
    }
}
