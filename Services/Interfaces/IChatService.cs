using UniLMS.API.Models.DTOs.Chat;

namespace UniLMS.API.Services.Interfaces;

public interface IChatService
{
    Task<AiChatResponseDto> SendMessageAsync(Guid userId, SendMessageDto dto);
    Task<ChatHistoryResponseDto> GetHistoryAsync(Guid userId, Guid courseId, int page = 1, int pageSize = 50);
    Task ClearHistoryAsync(Guid userId, Guid courseId);
}
