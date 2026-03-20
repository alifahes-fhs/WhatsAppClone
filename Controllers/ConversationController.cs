using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConversationController : ControllerBase
{
    private readonly AppDbContext _db;

    public ConversationController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetConversations()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var conversations = await _db.UserConversations
            .Where(uc => uc.UserId == userId)
            .Include(uc => uc.Conversation)
                .ThenInclude(c => c.Participants)
                    .ThenInclude(p => p.User)
            .Include(uc => uc.Conversation)
                .ThenInclude(c => c.Messages)
            .Select(uc => new ConversationDto(
                uc.ConversationId,
                uc.Conversation.IsGroup
                    ? uc.Conversation.GroupName ?? "Group"
                    : uc.Conversation.Participants
                        .Where(p => p.UserId != userId)
                        .Select(p => p.User.DisplayName)
                        .FirstOrDefault() ?? "Unknown",
                uc.Conversation.IsGroup
                    ? ""
                    : uc.Conversation.Participants
                        .Where(p => p.UserId != userId)
                        .Select(p => p.UserId)
                        .FirstOrDefault() ?? "",
                uc.Conversation.Messages
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => new MessageDto(m.Id, m.Content, m.Sender.DisplayName, m.SentAt, m.IsRead,m.IsDelivered))
                    .FirstOrDefault(),
                uc.Conversation.IsGroup,
                uc.Conversation.GroupName
            ))
            .ToListAsync();

        return Ok(conversations);
    }

    [HttpPost]
    public async Task<IActionResult> CreateConversation(CreateConversationDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var participant = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.ParticipantEmail);
        if (participant == null) return NotFound("User not found");

        var conversation = new Conversation();
        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        _db.UserConversations.AddRange(
            new UserConversation { UserId = userId, ConversationId = conversation.Id },
            new UserConversation { UserId = participant.Id, ConversationId = conversation.Id }
        );
        await _db.SaveChangesAsync();

        return Ok(new { conversationId = conversation.Id });
    }

    [HttpGet("{id}/messages")]
    public async Task<IActionResult> GetMessages(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == id && uc.UserId == userId);
        if (!isMember) return Forbid();

        var messages = await _db.Messages
            .Where(m => m.ConversationId == id)
            .Include(m => m.Sender)
            .OrderBy(m => m.SentAt)
            .Select(m => new MessageDto(m.Id, m.Content, m.Sender.DisplayName, m.SentAt, m.IsRead,m.IsDelivered))
            .ToListAsync();

        return Ok(messages);
    }

    [HttpPost("{id}/messages")]
    public async Task<IActionResult> SendMessage(int id, [FromBody] string content)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == id && uc.UserId == userId);
        if (!isMember) return Forbid();

        var message = new Message
        {
            Content = content,
            SenderId = userId,
            ConversationId = id
        };

        _db.Messages.Add(message);
        await _db.SaveChangesAsync();

        return Ok(new { messageId = message.Id });
    }

    [HttpPost("group")]
    public async Task<IActionResult> CreateGroup(CreateGroupDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var conversation = new Conversation
        {
            IsGroup = true,
            GroupName = dto.GroupName,
            GroupAdminId = userId
        };

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        _db.UserConversations.Add(new UserConversation
        {
            UserId = userId,
            ConversationId = conversation.Id
        });

        foreach (var email in dto.MemberEmails)
        {
            var member = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (member == null) continue;

            _db.UserConversations.Add(new UserConversation
            {
                UserId = member.Id,
                ConversationId = conversation.Id
            });
        }

        await _db.SaveChangesAsync();

        return Ok(new { conversationId = conversation.Id, groupName = dto.GroupName });
    }

    [HttpGet("{id}/members")]
    public async Task<IActionResult> GetMembers(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == id && uc.UserId == userId);
        if (!isMember) return Forbid();

        var members = await _db.UserConversations
            .Where(uc => uc.ConversationId == id)
            .Include(uc => uc.User)
            .Select(uc => new ContactDto(
                uc.User.Id,
                uc.User.DisplayName,
                uc.User.Email!
            ))
            .ToListAsync();

        return Ok(members);
    }

    [HttpPost("{id}/upload-picture")]
    public async Task<IActionResult> UploadGroupPicture(int id, IFormFile file)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == id && uc.UserId == userId);
        if (!isMember) return Forbid();

        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");

        var ext = Path.GetExtension(file.FileName).ToLower();
        var fileName = $"group_{id}{ext}";
        var path = Path.Combine("wwwroot", "images", fileName);

        using (var stream = new FileStream(path, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var conv = await _db.Conversations.FindAsync(id);
        conv!.GroupPicture = $"/images/{fileName}";
        await _db.SaveChangesAsync();

        return Ok(new { pictureUrl = conv.GroupPicture });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteConversation(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var isMember = await _db.UserConversations
            .AnyAsync(uc => uc.ConversationId == id && uc.UserId == userId);
        if (!isMember) return Forbid();

        var userConv = await _db.UserConversations
            .FirstOrDefaultAsync(uc => uc.ConversationId == id && uc.UserId == userId);

        _db.UserConversations.Remove(userConv!);
        await _db.SaveChangesAsync();

        return Ok("Conversation deleted");
    }

    // mark messages as read
[HttpPost("{id}/read")]
public async Task<IActionResult> MarkAsRead(int id)
{
    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    var messages = await _db.Messages
        .Where(m => m.ConversationId == id && m.SenderId != userId && !m.IsRead)
        .ToListAsync();

    foreach (var msg in messages)
    {
        msg.IsRead = true;
        msg.IsDelivered = true;
    }

    await _db.SaveChangesAsync();
    return Ok();
}
}