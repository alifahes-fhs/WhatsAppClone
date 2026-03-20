public class UserConversation
{
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
}