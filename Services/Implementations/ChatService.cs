using Microsoft.EntityFrameworkCore;
using UniLMS.API.Data;
using UniLMS.API.Models.DTOs.Chat;
using UniLMS.API.Models.Entities;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Services.Implementations;

public class ChatService : IChatService
{
    private readonly AppDbContext _db;
    private readonly IEnrollmentService _enrollment;
    private readonly HttpClient _aiClient;

    public ChatService(AppDbContext db, IEnrollmentService enrollment,
        IHttpClientFactory httpFactory)
    {
        _db = db;
        _enrollment = enrollment;
        _aiClient = httpFactory.CreateClient("AiService");
    }

    public async Task<AiChatResponseDto> SendMessageAsync(Guid userId, SendMessageDto dto)
    {
        // Verify enrollment
        if (!await _enrollment.IsEnrolledAsync(userId, dto.CourseId))
            throw new UnauthorizedAccessException("You must be enrolled in this course to chat.");

        // Get recent chat history (last 5 exchanges = 10 messages)
        var recentHistory = await _db.ChatMessages
            .Where(m => m.UserId == userId && m.CourseId == dto.CourseId)
            .OrderByDescending(m => m.Timestamp)
            .Take(10)
            .OrderBy(m => m.Timestamp)
            .Select(m => new AiChatHistoryItem
            {
                Role = m.Role == MessageRole.User ? "user" : "assistant",
                Content = m.MessageText
            })
            .ToListAsync();

        // Save user message
        var userMessage = new ChatMessage
        {
            UserId = userId,
            CourseId = dto.CourseId,
            Role = MessageRole.User,
            MessageText = dto.Message
        };
        _db.ChatMessages.Add(userMessage);
        await _db.SaveChangesAsync();

        // Call AI microservice
        var aiRequest = new AiChatRequestDto
        {
            Message = dto.Message,
            CourseId = dto.CourseId,
            History = recentHistory
        };

        var response = await _aiClient.PostAsJsonAsync("/chat", aiRequest);
        response.EnsureSuccessStatusCode();

        var aiResponse = await response.Content.ReadFromJsonAsync<AiChatResponseDto>()
            ?? throw new Exception("Failed to parse AI response.");

        // Save bot response
        var botMessage = new ChatMessage
        {
            UserId = userId,
            CourseId = dto.CourseId,
            Role = MessageRole.Bot,
            MessageText = aiResponse.Response
        };
        _db.ChatMessages.Add(botMessage);
        await _db.SaveChangesAsync();

        return aiResponse;
    }

    public async Task<ChatHistoryResponseDto> GetHistoryAsync(
        Guid userId, Guid courseId, int page = 1, int pageSize = 50)
    {
        var course = await _db.Courses.FindAsync(courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var messages = await _db.ChatMessages
            .Where(m => m.UserId == userId && m.CourseId == courseId)
            .OrderByDescending(m => m.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .OrderBy(m => m.Timestamp)
            .Select(m => new ChatMessageResponseDto
            {
                Id = m.Id,
                Role = m.Role.ToString(),
                MessageText = m.MessageText,
                Timestamp = m.Timestamp
            })
            .ToListAsync();

        return new ChatHistoryResponseDto
        {
            CourseId = courseId,
            CourseTitle = course.Title,
            Messages = messages
        };
    }

    public async Task ClearHistoryAsync(Guid userId, Guid courseId)
    {
        var messages = await _db.ChatMessages
            .Where(m => m.UserId == userId && m.CourseId == courseId)
            .ToListAsync();

        _db.ChatMessages.RemoveRange(messages);
        await _db.SaveChangesAsync();
    }
}
