using System;
using System.Collections.Generic;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// A Career Advisor conversation for a user. Schema only in Phase 2 — the
    /// Phase 7 chat service reads/writes through this and <see cref="ChatMessage"/>.
    /// </summary>
    public class ChatSession
    {
        public int ChatSessionId { get; set; }

        public int UserId { get; set; }

        public string? Title { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? LastMessageAt { get; set; }

        public virtual User User { get; set; } = null!;

        public virtual ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
