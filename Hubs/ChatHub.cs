using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[Authorize]
public class ChatHub : Hub
{
    private readonly AppDbContext _db;

    public ChatHub(AppDbContext db)
    {
        _db = db;
    }

    // لما يوزر يفتح محادثة
    public async Task JoinConversation(int conversationId)
    {
        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // تحقق إنه في المحادثة دي
        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == conversationId && uc.UserId == userId);

        if (!isMember) return;

        // انضم لـ group بتاع المحادثة دي
        await Groups.AddToGroupAsync(Context.ConnectionId, $"conv_{conversationId}");
    }

    // لما يبعت رسالة
    public async Task SendMessage(int conversationId, string content)
    {
        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // تحقق إنه في المحادثة دي
        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == conversationId && uc.UserId == userId);

        if (!isMember) return;

        // احفظ الرسالة في الداتابيز
        var message = new Message
        {
            Content = content,
            SenderId = userId,
            ConversationId = conversationId,
            IsDelivered = true
        };
        _db.Messages.Add(message);
        await _db.SaveChangesAsync();

        // جيب اسم المرسل
        var sender = await _db.Users.FindAsync(userId);

        // ابعت الرسالة لكل الناس في المحادثة دي فوراً
        await Clients.Group($"conv_{conversationId}").SendAsync("ReceiveMessage", new
        {
            id = message.Id,
            content = message.Content,
            senderName = sender!.DisplayName,
            sentAt = message.SentAt,
            isRead = message.IsRead
        });
    }

    // لما يوزر يكتب
    public async Task Typing(int conversationId)
    {
        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sender = await _db.Users.FindAsync(userId);

        await Clients.OthersInGroup($"conv_{conversationId}")
            .SendAsync("UserTyping", sender!.DisplayName);
    }



    public override async Task OnConnectedAsync()
{
    var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
    var user = await _db.Users.FindAsync(userId);
    if (user != null)
    {
        user.IsOnline = true;
        user.LastSeen = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }
    await base.OnConnectedAsync();
}

public override async Task OnDisconnectedAsync(Exception? exception)
{
    var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
    var user = await _db.Users.FindAsync(userId);
    if (user != null)
    {
        user.IsOnline = false;
        user.LastSeen = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }
    await base.OnDisconnectedAsync(exception);
}
}