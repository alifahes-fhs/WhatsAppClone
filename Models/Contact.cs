public class Contact
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = "";
    public User Owner { get; set; } = null!;
    public string ContactUserId { get; set; } = "";
    public User ContactUser { get; set; } = null!;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
     public bool IsBlocked { get; set; } = false;
}