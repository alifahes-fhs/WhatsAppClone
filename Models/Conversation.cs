public class Conversation
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsGroup { get; set; } = false;
    public string? GroupName { get; set; }
    public string? GroupAdminId { get; set; }
     public string? GroupPicture { get; set; }
    public ICollection<UserConversation> Participants { get; set; } = new List<UserConversation>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}