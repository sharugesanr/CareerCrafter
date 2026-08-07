using CareerCrafter.Core.Models;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CareerCrafter.Repositories.Implementations
{
    public class ChatRepository : IChatRepository
    {
        private readonly AppDbContext _context;

        public ChatRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ChatSession?> GetSessionByUserIdAsync(int userId)
        {
            return await _context.ChatSessions
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task AddSessionAsync(ChatSession session)
        {
            await _context.ChatSessions.AddAsync(session);
        }

        public async Task<List<ChatMessage>> GetMessagesBySessionIdAsync(int chatSessionId)
        {
            return await _context.ChatMessages
                .Where(m => m.ChatSessionId == chatSessionId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        public async Task AddMessageAsync(ChatMessage message)
        {
            await _context.ChatMessages.AddAsync(message);
        }

        public Task UpdateSessionAsync(ChatSession session)
        {
            _context.ChatSessions.Update(session);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
