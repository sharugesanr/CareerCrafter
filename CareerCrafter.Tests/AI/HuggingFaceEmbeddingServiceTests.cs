using System.Net;
using System.Text;
using System.Text.Json;
using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Services;
using CareerCrafter.Core.Exceptions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace CareerCrafter.Tests.AI
{
    /// <summary>
    /// Covers HuggingFaceEmbeddingService's two real-world response shapes: a flat sentence
    /// vector, and per-token vectors that must be mean-pooled into one vector — HuggingFace's
    /// feature-extraction endpoint returns either depending on the model.
    /// </summary>
    [TestFixture]
    public class HuggingFaceEmbeddingServiceTests
    {
        private static HuggingFaceEmbeddingService BuildService(
            HttpStatusCode statusCode,
            string responseBody,
            string apiKey = "test-api-key")
        {
            var handler = new StubHttpMessageHandler(statusCode, responseBody);
            var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://hf.test/") };

            var options = Options.Create(new EmbeddingProviderOptions
            {
                Provider = "HuggingFace",
                ApiKey = apiKey,
                Model = "sentence-transformers/all-MiniLM-L6-v2"
            });

            return new HuggingFaceEmbeddingService(httpClient, options);
        }

        [Test]
        public async Task GenerateEmbeddingAsync_FlatVectorResponse_ReturnsVectorDirectly()
        {
            var responseJson = JsonSerializer.Serialize(new[] { 0.1f, 0.2f, 0.3f });

            var service = BuildService(HttpStatusCode.OK, responseJson);

            var result = await service.GenerateEmbeddingAsync("some skill text");

            Assert.That(result, Is.EqualTo(new[] { 0.1f, 0.2f, 0.3f }).Within(0.0001));
        }

        [Test]
        public async Task GenerateEmbeddingAsync_PerTokenVectorsResponse_MeanPoolsIntoOneVector()
        {
            var responseJson = JsonSerializer.Serialize(new[]
            {
                new[] { 1.0f, 1.0f },
                new[] { 3.0f, 3.0f }
            });

            var service = BuildService(HttpStatusCode.OK, responseJson);

            var result = await service.GenerateEmbeddingAsync("some skill text");

            Assert.That(result, Is.EqualTo(new[] { 2.0f, 2.0f }).Within(0.0001));
        }

        [Test]
        public void GenerateEmbeddingAsync_MissingApiKey_ThrowsAIServiceException()
        {
            var service = BuildService(HttpStatusCode.OK, "[]", apiKey: "");

            Assert.ThrowsAsync<AIServiceException>(async () =>
                await service.GenerateEmbeddingAsync("text"));
        }

        [Test]
        public void GenerateEmbeddingAsync_NonSuccessStatusCode_ThrowsAIServiceException()
        {
            var service = BuildService(HttpStatusCode.ServiceUnavailable, "{\"error\":\"model loading\"}");

            Assert.ThrowsAsync<AIServiceException>(async () =>
                await service.GenerateEmbeddingAsync("text"));
        }

        private class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _statusCode;
            private readonly string _responseBody;

            public StubHttpMessageHandler(HttpStatusCode statusCode, string responseBody)
            {
                _statusCode = statusCode;
                _responseBody = responseBody;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = new HttpResponseMessage(_statusCode)
                {
                    Content = new StringContent(_responseBody, Encoding.UTF8, "application/json")
                };
                return Task.FromResult(response);
            }
        }
    }
}
