using Asp.Versioning;
using CareerCrafter.API.Extensions;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CareerCrafter.API.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize(Roles = "Employer")]
    public class EmployerController : ControllerBase
    {
        private readonly IEmployerService _service;
        private readonly ILogger<EmployerController> _logger;

        public EmployerController(IEmployerService service, ILogger<EmployerController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var result = await _service.GetProfileAsync(User.GetUserId());
            return Ok(result);
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateEmployerProfileDto dto)
        {
            var result = await _service.UpdateProfileAsync(User.GetUserId(), dto);
            _logger.LogInformation("User {UserId} updated employer profile successfully", User.GetUserId());
            return Ok(result);
        }
    }
}
