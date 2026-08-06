using System;

namespace CareerCrafter.Core.Models
{
    /// <summary>
    /// A single message within a <see cref="ChatSession"/>. "Sender" is "User" or
    /// "Assistant" rather than an enum, matching this codebase's existing convention
    /// of plain nvarchar status/role columns (see Application.Status, User.Role).
    /// </summary>
    public class ChatMessage
    {
        public int ChatMessageId { get; set; }

        public int ChatSessionId { get; set; }

        public string Sender { get; set; } = null!;

        public string Content { get; set; } = null!;

        public DateTime? SentAt { get; set; }

        public virtual ChatSession ChatSession { get; set; } = null!;
    }
}
