using Asp.Versioning;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize(Roles = "JobSeeker")]
    public class JobSeekerController : ControllerBase
    {
        private readonly IJobSeekerService _service;
        private readonly ILogger<JobSeekerController> _logger;

        public JobSeekerController(IJobSeekerService service, ILogger<JobSeekerController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var result = await _service.GetProfileAsync(GetUserId());
            return Ok(result);
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateJobSeekerProfileDto dto)
        {
            var result = await _service.UpdateProfileAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} updated profile successfully", GetUserId());
            return Ok(result);
        }

        [HttpGet("education")]
        public async Task<IActionResult> GetEducations()
        {
            var result = await _service.GetEducationsAsync(GetUserId());
            return Ok(result);
        }

        [HttpPost("education")]
        public async Task<IActionResult> AddEducation([FromBody] AddEducationDto dto)
        {
            var result = await _service.AddEducationAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} added education record", GetUserId());
            return Ok(result);
        }

        [HttpDelete("education/{educationId}")]
        public async Task<IActionResult> DeleteEducation(int educationId)
        {
            await _service.DeleteEducationAsync(GetUserId(), educationId);
            _logger.LogInformation("User {UserId} deleted education {EducationId}", GetUserId(), educationId);
            return Ok(new { message = "Education deleted successfully." });
        }

        [HttpGet("experience")]
        public async Task<IActionResult> GetExperiences()
        {
            var result = await _service.GetExperiencesAsync(GetUserId());
            return Ok(result);
        }

        [HttpPost("experience")]
        public async Task<IActionResult> AddExperience([FromBody] AddExperienceDto dto)
        {
            var result = await _service.AddExperienceAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} added experience record", GetUserId());
            return Ok(result);
        }

        [HttpDelete("experience/{experienceId}")]
        public async Task<IActionResult> DeleteExperience(int experienceId)
        {
            await _service.DeleteExperienceAsync(GetUserId(), experienceId);
            _logger.LogInformation("User {UserId} deleted experience {ExperienceId}", GetUserId(), experienceId);
            return Ok(new { message = "Experience deleted successfully." });
        }
    }
}
