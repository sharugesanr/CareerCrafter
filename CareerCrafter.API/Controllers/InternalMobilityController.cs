using Asp.Versioning;
using CareerCrafter.API.Extensions;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CareerCrafter.API.Controllers
{
    /// <summary>
    /// Job Seeker-facing side of the Internal Mobility request workflow (Enterprise Architecture
    /// Refactor, Phase 4): browse Approved organizations and their Active Employers, submit a
    /// request to become an internal employee, and track your own request history. The
    /// Organization-Admin-facing review half of this workflow lives in
    /// OrganizationAdminController. Uses ClaimsPrincipalExtensions.GetUserId() — not the private
    /// duplicated GetUserId() still on JobSeekerController — for every endpoint here, per the
    /// standard adopted for new controllers since Phase 2 (see EmployerController).
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/internal-mobility")]
    [ApiController]
    [Authorize(Roles = "JobSeeker")]
    public class InternalMobilityController : ControllerBase
    {
        private readonly IEmployeeOrganizationService _service;
        private readonly ILogger<InternalMobilityController> _logger;

        public InternalMobilityController(IEmployeeOrganizationService service, ILogger<InternalMobilityController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Picker step 1 — Approved organizations that have actually hired this candidate
        /// (Enterprise Architecture Refactor, Phase 9 — see IEmployeeOrganizationService.GetJoinableOrganizationsAsync).
        /// </summary>
        [HttpGet("organizations")]
        public async Task<IActionResult> GetJoinableOrganizations()
        {
            var result = await _service.GetJoinableOrganizationsAsync(User.GetUserId());
            return Ok(result);
        }

        /// <summary>Picker step 2 — Active Employers within the chosen organization who actually hired this candidate.</summary>
        [HttpGet("organizations/{organizationId:int}/employers")]
        public async Task<IActionResult> GetJoinableEmployers(int organizationId)
        {
            var result = await _service.GetJoinableEmployersAsync(User.GetUserId(), organizationId);
            return Ok(result);
        }

        [HttpPost("requests")]
        public async Task<IActionResult> SubmitRequest([FromBody] SubmitEmployeeOrganizationRequestDto dto)
        {
            var result = await _service.SubmitRequestAsync(User.GetUserId(), dto);
            _logger.LogInformation(
                "User {UserId} submitted an internal-employee request for Organization {OrganizationId}",
                User.GetUserId(), dto.OrganizationId);
            return Ok(result);
        }

        [HttpGet("requests/mine")]
        public async Task<IActionResult> GetMyRequests()
        {
            var result = await _service.GetMyRequestsAsync(User.GetUserId());
            return Ok(result);
        }
    }
}
