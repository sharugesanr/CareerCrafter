using System;
using System.ComponentModel.DataAnnotations;

namespace CareerCrafter.Core.DTOs
{
    public class SendChatMessageDto
    {
        [Required]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
    }

    public class ChatMessageDto
    {
        public int ChatMessageId { get; set; }

        /// <summary>"User" or "Assistant".</summary>
        public string Sender { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime? SentAt { get; set; }
    }

    /// <summary>
    /// Response to sending a message — both the just-persisted user message and the assistant's
    /// reply, so the frontend can append both to the thread without a second round-trip.
    /// </summary>
    public class ChatExchangeDto
    {
        public ChatMessageDto UserMessage { get; set; } = null!;
        public ChatMessageDto AssistantMessage { get; set; } = null!;
    }
}
