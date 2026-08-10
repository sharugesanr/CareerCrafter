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
    [Route("api/v{version:apiVersion}/applications")]
    [ApiController]
    public class ApplicationController : ControllerBase
    {
        private readonly IApplicationService _service;
        private readonly ILogger<ApplicationController> _logger;

        public ApplicationController(IApplicationService service, ILogger<ApplicationController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> Apply([FromBody] CreateApplicationDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.ApplyAsync(GetUserId(), dto);
            _logger.LogInformation("User {UserId} applied to job {JobId}", GetUserId(), dto.JobId);
            return StatusCode(201, result);
        }

        [HttpGet("my-applications")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetMyApplications()
        {
            var result = await _service.GetMyApplicationsAsync(GetUserId());
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> GetApplicationById(int id)
        {
            var result = await _service.GetApplicationByIdAsync(GetUserId(), id);
            return Ok(result);
        }

        [HttpPatch("{id}/withdraw")]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> WithdrawApplication(int id)
        {
            await _service.WithdrawApplicationAsync(GetUserId(), id);
            _logger.LogInformation("User {UserId} withdrew application {ApplicationId}", GetUserId(), id);
            return Ok(new { message = "Application withdrawn successfully." });
        }

        [HttpGet("job/{jobId}")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> GetApplicantsByJob(int jobId)
        {
            var result = await _service.GetApplicantsByJobAsync(GetUserId(), jobId);
            return Ok(result);
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> UpdateApplicationStatus(int id, [FromBody] UpdateApplicationStatusDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.UpdateApplicationStatusAsync(GetUserId(), id, dto);
            _logger.LogInformation("User {UserId} updated application {ApplicationId} status to {Status}", GetUserId(), id, dto.Status);
            return Ok(result);
        }

        [HttpGet("{id}/candidate-profile")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> GetCandidateProfile(int id)
        {
            var result = await _service.GetCandidateProfileAsync(GetUserId(), id);
            return Ok(result);
        }

        /// <summary>
        /// AI match score breakdown for one Application — matched/missing skills plus the
        /// human-readable rationale (Enterprise Architecture Refactor, Phase 9). Lazily fetched
        /// per-applicant on the Employer's Applicants page, since ApplicantDto already carries
        /// the score/summary for the whole list.
        /// </summary>
        [HttpGet("{id}/match-explanation")]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> GetApplicationMatchExplanation(int id)
        {
            var result = await _service.GetApplicationMatchExplanationAsync(GetUserId(), id);
            return Ok(result);
        }
    }
}
