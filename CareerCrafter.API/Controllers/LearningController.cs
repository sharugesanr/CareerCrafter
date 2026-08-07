using Asp.Versioning;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/learning")]
    [ApiController]
    [Authorize(Roles = "JobSeeker")]
    public class LearningController : ControllerBase
    {
        private readonly ILearningRecommendationService _service;

        public LearningController(ILearningRecommendationService service)
        {
            _service = service;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet("recommendations/{jobId}")]
        public async Task<IActionResult> GetRecommendations(int jobId)
        {
            var result = await _service.GetRecommendationsForJobAsync(GetUserId(), jobId);
            return Ok(result);
        }

        [HttpPatch("recommendations/{id}/dismiss")]
        public async Task<IActionResult> DismissRecommendation(int id)
        {
            await _service.DismissRecommendationAsync(GetUserId(), id);
            return Ok(new { message = "Recommendation dismissed." });
        }
    }
}
