using Asp.Versioning;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    /// <summary>
    /// Skill Profiling (Phase 4 / T37) — lets a candidate view their structured skill profile
    /// (both manually-entered and AI-extracted rows) and manage manual entries directly.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/skill-profile")]
    [ApiController]
    [Authorize(Roles = "JobSeeker")]
    public class SkillProfileController : ControllerBase
    {
        private readonly ISkillProfileService _service;
        private readonly ILogger<SkillProfileController> _logger;

        public SkillProfileController(ISkillProfileService service, ILogger<SkillProfileController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetMySkillProfile()
        {
            var result = await _service.GetMySkillProfileAsync(GetUserId());
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> AddSkill([FromBody] AddSkillProfileDto dto)
        {
            var result = await _service.AddSkillAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} added skill '{SkillName}' to their profile.", GetUserId(), dto.SkillName);
            return StatusCode(201, result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSkill(int id, [FromBody] UpdateSkillProfileDto dto)
        {
            var result = await _service.UpdateSkillAsync(GetUserId(), id, dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSkill(int id)
        {
            await _service.DeleteSkillAsync(GetUserId(), id);
            _logger.LogInformation("User {UserId} removed skill profile entry {SkillProfileId}.", GetUserId(), id);
            return Ok(new { message = "Skill removed successfully." });
        }
    }
}
