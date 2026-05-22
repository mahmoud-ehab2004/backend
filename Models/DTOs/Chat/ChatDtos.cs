using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.DTOs.Chat;

public class SendMessageDto
{
    [Required]
    public Guid CourseId { get; set; }

    [Required]
    public string Message { get; set; } = string.Empty;
}

public class ChatMessageResponseDto
{
    public Guid Id { get; set; }
    public string Role { get; set; } = string.Empty; // "User" or "Bot"
    public string MessageText { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class ChatHistoryResponseDto
{
    public Guid CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public List<ChatMessageResponseDto> Messages { get; set; } = new();
}

// DTO sent to AI Microservice
public class AiChatRequestDto
{
    public string Message { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public List<AiChatHistoryItem> History { get; set; } = new();
}

public class AiChatHistoryItem
{
    public string Role { get; set; } = string.Empty; // "user" or "assistant"
    public string Content { get; set; } = string.Empty;
}

// DTO received from AI Microservice
public class AiChatResponseDto
{
    public string Response { get; set; } = string.Empty;
    public List<string>? Sources { get; set; }
}
