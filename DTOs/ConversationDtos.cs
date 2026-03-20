public record CreateConversationDto(string ParticipantEmail);

public record MessageDto(int Id, string Content, string SenderName, DateTime SentAt, bool IsRead,bool IsDelivered);

public record ConversationDto(
    int Id,
    string ParticipantName,
    string ParticipantId,
    MessageDto? LastMessage,
    bool IsGroup,
    string? GroupName
);

public record AddContactDto(string Email);

public record ContactDto(string UserId, string DisplayName, string Email);

public record CreateGroupDto(string GroupName, List<string> MemberEmails);