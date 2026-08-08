using Asp.Versioning;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CareerCrafter.API.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize(Roles = "PlatformAdmin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IAdminService adminService, ILogger<AdminController> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetPlatformStats()
        {
            var result = await _adminService.GetPlatformStatsAsync();
            return Ok(result);
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var result = await _adminService.GetAllUsersAsync();
            return Ok(result);
        }

        [HttpGet("jobs")]
        public async Task<IActionResult> GetAllJobs()
        {
            var result = await _adminService.GetAllJobsAsync();
            return Ok(result);
        }

        [HttpDelete("purge-resumes")]
        public async Task<IActionResult> PurgeDeletedResumes()
        {
            var result = await _adminService.PurgeDeletedResumesAsync();
            _logger.LogInformation("Admin purge resumes - Deleted: {Deleted}, Skipped: {Skipped}", result.Deleted, result.Skipped);
            return Ok(result);
        }

        [HttpPost("backfill-skill-profiles")]
        public async Task<IActionResult> BackfillSkillProfiles()
        {
            var result = await _adminService.BackfillResumeSkillProfilesAsync();
            _logger.LogInformation(
                "Admin backfill skill profiles - Processed: {Processed}, Skipped: {Skipped}, Failed: {Failed}",
                result.Processed, result.Skipped, result.Failed);
            return Ok(result);
        }

        [HttpPost("backfill-job-embeddings")]
        public async Task<IActionResult> BackfillJobEmbeddings()
        {
            var result = await _adminService.BackfillJobEmbeddingsAsync();
            _logger.LogInformation(
                "Admin backfill job embeddings - Processed: {Processed}, Skipped: {Skipped}, Failed: {Failed}",
                result.Processed, result.Skipped, result.Failed);
            return Ok(result);
        }

        [HttpPost("backfill-skill-embeddings")]
        public async Task<IActionResult> BackfillSkillEmbeddings()
        {
            var result = await _adminService.BackfillSkillEmbeddingsAsync();
            _logger.LogInformation(
                "Admin backfill skill embeddings - Processed: {Processed}, Skipped: {Skipped}, Failed: {Failed}",
                result.Processed, result.Skipped, result.Failed);
            return Ok(result);
        }

        [HttpGet("match-quality")]
        public async Task<IActionResult> GetMatchQualityStats()
        {
            var result = await _adminService.GetMatchQualityStatsAsync();
            return Ok(result);
        }

        [HttpGet("application-funnel")]
        public async Task<IActionResult> GetApplicationFunnelStats()
        {
            var result = await _adminService.GetApplicationFunnelStatsAsync();
            return Ok(result);
        }

        [HttpPost("seed-learning-resources")]
        public async Task<IActionResult> SeedLearningResources()
        {
            var result = await _adminService.SeedLearningResourcesAsync();
            _logger.LogInformation(
                "Admin seed learning resources - Created: {ResourcesCreated}", result.ResourcesCreated);
            return Ok(result);
        }

        [HttpPost("seed-demo-organizations")]
        public async Task<IActionResult> SeedDemoOrganizations()
        {
            var result = await _adminService.SeedDemoOrganizationsAsync();
            _logger.LogInformation(
                "Admin seed demo organizations - Organizations: {OrganizationsCreated}, Departments: {DepartmentsCreated}, Employers: {EmployersCreated}",
                result.OrganizationsCreated, result.DepartmentsCreated, result.EmployersCreated);
            return Ok(result);
        }
    }
}
