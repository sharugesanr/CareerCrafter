using Asp.Versioning;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CareerCrafter.API.Controllers
{
    /// <summary>
    /// Platform Admin's organization management surface (Enterprise Architecture Refactor,
    /// Phase 3): list every organization on the platform, inspect one, and drive its
    /// verification workflow. Everything here is Platform-Admin-only — an Organization Admin's
    /// view of their OWN organization is a separate, more limited endpoint added in Phase 4.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/organizations")]
    [Authorize(Roles = "PlatformAdmin")]
    public class OrganizationController : ControllerBase
    {
        private readonly IOrganizationService _organizationService;
        private readonly ILogger<OrganizationController> _logger;

        public OrganizationController(IOrganizationService organizationService, ILogger<OrganizationController> logger)
        {
            _organizationService = organizationService;
            _logger = logger;
        }

        /// <summary>Lists every organization. Optional ?status=Pending|Approved|Rejected|Suspended filter.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status)
        {
            var result = await _organizationService.GetAllAsync(status);
            return Ok(result);
        }

        [HttpGet("analytics")]
        public async Task<IActionResult> GetAnalytics()
        {
            var result = await _organizationService.GetAnalyticsAsync();
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _organizationService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPatch("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            var result = await _organizationService.ApproveAsync(id);
            _logger.LogInformation("Platform Admin approved organization {OrganizationId}.", id);
            return Ok(result);
        }

        [HttpPatch("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectOrganizationDto dto)
        {
            var result = await _organizationService.RejectAsync(id, dto);
            _logger.LogInformation("Platform Admin rejected organization {OrganizationId}.", id);
            return Ok(result);
        }

        [HttpPatch("{id:int}/suspend")]
        public async Task<IActionResult> Suspend(int id, [FromBody] SuspendOrganizationDto dto)
        {
            var result = await _organizationService.SuspendAsync(id, dto);
            _logger.LogInformation("Platform Admin suspended organization {OrganizationId}.", id);
            return Ok(result);
        }

        [HttpPatch("{id:int}/reactivate")]
        public async Task<IActionResult> Reactivate(int id)
        {
            var result = await _organizationService.ReactivateAsync(id);
            _logger.LogInformation("Platform Admin reactivated organization {OrganizationId}.", id);
            return Ok(result);
        }
    }
}
