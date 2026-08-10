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
    /// An Organization Admin's own management surface (Enterprise Architecture Refactor, Phase 4):
    /// creating/disabling Employers, managing Departments, and reviewing internal-employee
    /// requests submitted against their organization. Every action is scoped to the caller's own
    /// OrganizationId, read from the JWT via ClaimsPrincipalExtensions.GetRequiredOrganizationId()
    /// — no route parameter for organization id exists anywhere in this controller, so there is
    /// no way for an Organization Admin to even name another organization, let alone act on it.
    /// The Platform Admin's view of EVERY organization is the separate OrganizationController
    /// from Phase 3; the Job Seeker-facing half of the internal-employee request workflow is
    /// InternalMobilityController.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/organization-admin")]
    [ApiController]
    [Authorize(Roles = "OrganizationAdmin")]
    public class OrganizationAdminController : ControllerBase
    {
        private readonly IEmployerService _employerService;
        private readonly IDepartmentService _departmentService;
        private readonly IEmployeeOrganizationService _employeeOrganizationService;
        private readonly ILogger<OrganizationAdminController> _logger;

        public OrganizationAdminController(
            IEmployerService employerService,
            IDepartmentService departmentService,
            IEmployeeOrganizationService employeeOrganizationService,
            ILogger<OrganizationAdminController> logger)
        {
            _employerService = employerService;
            _departmentService = departmentService;
            _employeeOrganizationService = employeeOrganizationService;
            _logger = logger;
        }

        // ---- Employer management ----

        [HttpGet("employers")]
        public async Task<IActionResult> GetEmployers()
        {
            var result = await _employerService.GetByOrganizationAsync(User.GetRequiredOrganizationId());
            return Ok(result);
        }

        [HttpPost("employers")]
        public async Task<IActionResult> CreateEmployer([FromBody] CreateEmployerDto dto)
        {
            var result = await _employerService.CreateEmployerAsync(User.GetRequiredOrganizationId(), dto);
            _logger.LogInformation(
                "Organization Admin {UserId} created Employer {EmployerProfileId}",
                User.GetUserId(), result.EmployerProfileId);
            return Ok(result);
        }

        [HttpPatch("employers/{employerProfileId:int}/disable")]
        public async Task<IActionResult> DisableEmployer(int employerProfileId)
        {
            var result = await _employerService.DisableEmployerAsync(User.GetRequiredOrganizationId(), employerProfileId);
            _logger.LogInformation(
                "Organization Admin {UserId} disabled Employer {EmployerProfileId}",
                User.GetUserId(), employerProfileId);
            return Ok(result);
        }

        /// <summary>Not part of the original "create/disable" spec — see EmployerService.EnableEmployerAsync.</summary>
        [HttpPatch("employers/{employerProfileId:int}/enable")]
        public async Task<IActionResult> EnableEmployer(int employerProfileId)
        {
            var result = await _employerService.EnableEmployerAsync(User.GetRequiredOrganizationId(), employerProfileId);
            _logger.LogInformation(
                "Organization Admin {UserId} re-enabled Employer {EmployerProfileId}",
                User.GetUserId(), employerProfileId);
            return Ok(result);
        }

        // ---- Department management ----

        [HttpGet("departments")]
        public async Task<IActionResult> GetDepartments()
        {
            var result = await _departmentService.GetByOrganizationAsync(User.GetRequiredOrganizationId());
            return Ok(result);
        }

        [HttpPost("departments")]
        public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentDto dto)
        {
            var result = await _departmentService.CreateAsync(User.GetRequiredOrganizationId(), dto);
            _logger.LogInformation(
                "Organization Admin {UserId} created Department {DepartmentId}",
                User.GetUserId(), result.DepartmentId);
            return Ok(result);
        }

        // ---- Internal-employee request review ----

        /// <summary>Optional ?status=Pending|Approved|Rejected filter.</summary>
        [HttpGet("employee-requests")]
        public async Task<IActionResult> GetEmployeeRequests([FromQuery] string? status)
        {
            var result = await _employeeOrganizationService.GetByOrganizationAsync(User.GetRequiredOrganizationId(), status);
            return Ok(result);
        }

        [HttpPatch("employee-requests/{employeeOrganizationId:int}/approve")]
        public async Task<IActionResult> ApproveEmployeeRequest(int employeeOrganizationId, [FromBody] ReviewEmployeeOrganizationRequestDto dto)
        {
            var result = await _employeeOrganizationService.ApproveAsync(User.GetRequiredOrganizationId(), employeeOrganizationId, dto);
            _logger.LogInformation(
                "Organization Admin {UserId} approved internal-employee request {EmployeeOrganizationId}",
                User.GetUserId(), employeeOrganizationId);
            return Ok(result);
        }

        [HttpPatch("employee-requests/{employeeOrganizationId:int}/reject")]
        public async Task<IActionResult> RejectEmployeeRequest(int employeeOrganizationId, [FromBody] RejectEmployeeOrganizationRequestDto dto)
        {
            var result = await _employeeOrganizationService.RejectAsync(User.GetRequiredOrganizationId(), employeeOrganizationId, dto);
            _logger.LogInformation(
                "Organization Admin {UserId} rejected internal-employee request {EmployeeOrganizationId}",
                User.GetUserId(), employeeOrganizationId);
            return Ok(result);
        }

        /// <summary>
        /// Revokes a previously-Approved internal employee's membership (Enterprise Architecture
        /// Refactor, Phase 9). See IEmployeeOrganizationService.RemoveAsync.
        /// </summary>
        [HttpPatch("employee-requests/{employeeOrganizationId:int}/remove")]
        public async Task<IActionResult> RemoveEmployeeRequest(int employeeOrganizationId, [FromBody] RemoveEmployeeOrganizationRequestDto dto)
        {
            var result = await _employeeOrganizationService.RemoveAsync(User.GetRequiredOrganizationId(), employeeOrganizationId, dto);
            _logger.LogInformation(
                "Organization Admin {UserId} removed internal-employee status for request {EmployeeOrganizationId}",
                User.GetUserId(), employeeOrganizationId);
            return Ok(result);
        }
    }
}
