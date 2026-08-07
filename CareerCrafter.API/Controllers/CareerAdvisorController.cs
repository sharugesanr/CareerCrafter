using Asp.Versioning;
using CareerCrafter.Core.DTOs;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CareerCrafter.API.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/career-advisor")]
    [ApiController]
    [Authorize(Roles = "JobSeeker")]
    public class CareerAdvisorController : ControllerBase
    {
        private readonly ICareerAdvisorService _service;

        public CareerAdvisorController(ICareerAdvisorService service)
        {
            _service = service;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory()
        {
            var result = await _service.GetHistoryAsync(GetUserId());
            return Ok(result);
        }

        [HttpPost("messages")]
        public async Task<IActionResult> SendMessage([FromBody] SendChatMessageDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.SendMessageAsync(GetUserId(), dto.Message);
            return Ok(result);
        }
    }
}
