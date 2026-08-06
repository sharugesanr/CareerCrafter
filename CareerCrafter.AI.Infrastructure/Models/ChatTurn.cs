namespace CareerCrafter.AI.Infrastructure.Models
{
    /// <summary>One turn in a chat-style conversation sent to the chat completion provider.</summary>
    public class ChatTurn
    {
        public ChatTurn(string role, string content)
        {
            Role = role;
            Content = content;
        }

        /// <summary>"user" or "assistant".</summary>
        public string Role { get; }

        public string Content { get; }
    }
}
