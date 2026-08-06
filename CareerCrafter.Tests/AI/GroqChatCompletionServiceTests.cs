using System.Net;
using System.Text;
using System.Text.Json;
using CareerCrafter.AI.Infrastructure.Configuration;
using CareerCrafter.AI.Infrastructure.Models;
using CareerCrafter.AI.Infrastructure.Services;
using CareerCrafter.Core.Exceptions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace CareerCrafter.Tests.AI
{
    /// <summary>
    /// Template for every later AI service test (Phase 4+): fake the outbound HttpClient with a
    /// stub HttpMessageHandler instead of calling the real Groq API, in the same spirit as this
    /// codebase's existing repository-mocking tests (see CareerCrafter.Tests.Services). Copy
    /// this shape for ResumeParsingService, ExplainabilityService, CareerAdvisorService, etc.
    /// </summary>
    [TestFixture]
    public class GroqChatCompletionServiceTests
    {
        private static GroqChatCompletionService BuildService(
            HttpStatusCode statusCode,
            string responseBody,
            string apiKey = "test-api-key")
        {
            var handler = new StubHttpMessageHandler(statusCode, responseBody);
            var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.groq.test/") };

            var options = Options.Create(new GroqApiOptions
            {
                ApiKey = apiKey,
                Model = "llama-3.3-70b-versatile",
                MaxTokens = 1024
            });

            return new GroqChatCompletionService(httpClient, options);
        }

        [Test]
        public async Task CompleteAsync_SuccessResponse_ReturnsParsedContent()
        {
            var responseJson = JsonSerializer.Serialize(new
            {
                choices = new[]
                {
                    new
                    {
                        message = new { role = "assistant", content = "Hello from Groq." },
                        finish_reason = "stop"
                    }
                },
                usage = new { prompt_tokens = 10, completion_tokens = 4 }
            });

            var service = BuildService(HttpStatusCode.OK, responseJson);

            var result = await service.CompleteAsync(
                "You are a helpful assistant.",
                new[] { new ChatTurn("user", "Say hello.") });

            Assert.That(result.Content, Is.EqualTo("Hello from Groq."));
            Assert.That(result.StopReason, Is.EqualTo("stop"));
            Assert.That(result.InputTokens, Is.EqualTo(10));
            Assert.That(result.OutputTokens, Is.EqualTo(4));
        }

        [Test]
        public void CompleteAsync_MissingApiKey_ThrowsAIServiceException()
        {
            var service = BuildService(HttpStatusCode.OK, "{}", apiKey: "");

            Assert.ThrowsAsync<AIServiceException>(async () =>
                await service.CompleteAsync("system", new[] { new ChatTurn("user", "hi") }));
        }

        [Test]
        public void CompleteAsync_NonSuccessStatusCode_ThrowsAIServiceException()
        {
            var service = BuildService(HttpStatusCode.TooManyRequests, "{\"error\":\"rate limited\"}");

            Assert.ThrowsAsync<AIServiceException>(async () =>
                await service.CompleteAsync("system", new[] { new ChatTurn("user", "hi") }));
        }

        /// <summary>Minimal fake HttpMessageHandler returning a fixed status/body for every request.</summary>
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
