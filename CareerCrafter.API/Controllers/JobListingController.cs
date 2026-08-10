using Asp.Versioning;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/jobs")]
    [ApiController]
    public class JobListingController : ControllerBase
    {
        private readonly IJobListingService _service;
        private readonly IResumeMatchService _resumeMatchService;
        private readonly ILogger<JobListingController> _logger;

        public JobListingController(IJobListingService service, IResumeMatchService resumeMatchService, ILogger<JobListingController> logger)
        {
            _service = service;
            _resumeMatchService = resumeMatchService;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> SearchJobs([FromQuery] JobSearchDto searchDto)
        {
            var result = await _service.SearchJobsAsync(searchDto);
            return Ok(result);
        }

        [HttpGet("recommended")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetRecommendedJobs()
        {
            var result = await _service.GetRecommendedJobsAsync(GetUserId());
            return Ok(result);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetJobById(int id)
        {
            var result = await _service.GetJobByIdAsync(id);
            if (result == null)
                return NotFound(new { message = "Job not found." });
            return Ok(result);
        }

        [HttpGet("{id}/match-explanation")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetMatchExplanation(int id)
        {
            var result = await _service.GetMatchExplanationAsync(GetUserId(), id);
            return Ok(result);
        }

        /// <summary>
        /// Per-resume match scores for this job (Enterprise Architecture Refactor, Phase 9 / item
        /// 6) — one ResumeMatchDto per active resume the candidate has, so they can see which
        /// resume best fits this job before picking one on the apply form.
        /// </summary>
        [HttpGet("{id}/resume-matches")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetResumeMatches(int id)
        {
            var result = await _resumeMatchService.GetResumeMatchesForJobAsync(GetUserId(), id);
            return Ok(result);
        }

        [HttpGet("internal-mobility")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetInternalMobilityJobs()
        {
            var result = await _service.GetInternalMobilityJobsAsync(GetUserId());
            return Ok(result);
        }

        [HttpGet("my-listings")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> GetMyListings()
        {
            var result = await _service.GetMyListingsAsync(GetUserId());
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> CreateJob([FromBody] CreateJobListingDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.CreateJobAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} created job listing '{Title}'", GetUserId(), dto.Title);
            return StatusCode(201, result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> UpdateJob(int id, [FromBody] UpdateJobListingDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.UpdateJobAsync(GetUserId(), id, dto);
            _logger.LogInformation("User {UserId} updated job listing {JobId}", GetUserId(), id);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> SoftDeleteJob(int id)
        {
            await _service.SoftDeleteJobAsync(GetUserId(), id);
            _logger.LogInformation("User {UserId} deactivated job listing {JobId}", GetUserId(), id);
            return Ok(new { message = "Job listing deactivated successfully." });
        }

        [HttpPatch("{id}/reactivate")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> ReactivateJob(int id)
        {
            await _service.ReactivateJobAsync(GetUserId(), id);
            _logger.LogInformation("User {UserId} reactivated job listing {JobId}", GetUserId(), id);
            return Ok(new { message = "Job listing reactivated successfully." });
        }
    }
}
