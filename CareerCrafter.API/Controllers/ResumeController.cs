using Asp.Versioning;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/resume")]
    [ApiController]
    public class ResumeController : ControllerBase
    {
        private readonly IResumeService _service;
        private readonly ILogger<ResumeController> _logger;

        public ResumeController(IResumeService service, ILogger<ResumeController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("upload")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> UploadResume(IFormFile file)
        {
            var result = await _service.UploadResumeAsync(GetUserId(), file);
            _logger.LogInformation("User {UserId} uploaded resume '{FileName}'", GetUserId(), result.FileName);
            return StatusCode(201, result);
        }

        [HttpGet]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetMyResumes()
        {
            var result = await _service.GetMyResumesAsync(GetUserId());
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetResumeById(int id)
        {
            var result = await _service.GetResumeByIdAsync(GetUserId(), id);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> DeleteResume(int id)
        {
            await _service.DeleteResumeAsync(GetUserId(), id);
            _logger.LogInformation("User {UserId} deleted resume {ResumeId}", GetUserId(), id);
            return Ok(new { message = "Resume deleted successfully." });
        }

        [HttpGet("{id}/download")]
        [Authorize]
        public async Task<IActionResult> DownloadResume(int id)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            var (bytes, fileName) = role == "Employer"
                ? await _service.DownloadResumeForEmployerAsync(GetUserId(), id)
                : await _service.DownloadResumeForJobSeekerAsync(GetUserId(), id);

            return File(bytes, "application/octet-stream", fileName);
        }
    }
}
