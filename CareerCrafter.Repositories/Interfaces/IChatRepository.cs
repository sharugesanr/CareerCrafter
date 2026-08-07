using CareerCrafter.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Interfaces
{
    /// <summary>
    /// Career Advisor chat persistence (Phase 7 / T58-T59). ChatSession and ChatMessage are
    /// modeled as a single aggregate here — messages are never queried independently of their
    /// session — so one repository covers both rather than splitting into two near-empty ones.
    /// </summary>
    public interface IChatRepository
    {
        /// <summary>The candidate's single ongoing advisor conversation, or null if they've never messaged it.</summary>
        Task<ChatSession?> GetSessionByUserIdAsync(int userId);

        Task AddSessionAsync(ChatSession session);

        Task<List<ChatMessage>> GetMessagesBySessionIdAsync(int chatSessionId);

        Task AddMessageAsync(ChatMessage message);

        Task UpdateSessionAsync(ChatSession session);

        Task SaveChangesAsync();
    }
}
