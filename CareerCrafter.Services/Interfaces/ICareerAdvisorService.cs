using CareerCrafter.Core.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerCrafter.Services.Interfaces
{
    /// <summary>
    /// Career Advisor chat (Phase 7 / T58-T59) — a single ongoing conversation per candidate,
    /// scoped to career guidance by the CareerAdvisor prompt template (Phase 3).
    /// </summary>
    public interface ICareerAdvisorService
    {
        /// <summary>Appends the candidate's message, gets the advisor's reply, and persists both.</summary>
        Task<ChatExchangeDto> SendMessageAsync(int userId, string message, CancellationToken cancellationToken = default);

        /// <summary>Full message history for the candidate's advisor conversation, oldest first. Empty if they've never messaged it.</summary>
        Task<List<ChatMessageDto>> GetHistoryAsync(int userId);
    }
}
