public class Message
{
    public int Id { get; set; }
    public string Content { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
    public string SenderId { get; set; } = "";
    public User Sender { get; set; } = null!;
    public int ConversationId { get; set; }
    public bool IsDelivered { get; set; } = false;
    
       
    public Conversation Conversation { get; set; } = null!;
}