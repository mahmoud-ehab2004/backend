using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLMS.API.Models.DTOs.Chat;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chat;

    public ChatController(IChatService chat) => _chat = chat;

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("send")]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
    {
        var result = await _chat.SendMessageAsync(GetUserId(), dto);
        return Ok(result);
    }

    [HttpGet("history/{courseId}")]
    public async Task<IActionResult> GetHistory(
        Guid courseId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await _chat.GetHistoryAsync(GetUserId(), courseId, page, pageSize);
        return Ok(result);
    }

    [HttpDelete("history/{courseId}")]
    public async Task<IActionResult> ClearHistory(Guid courseId)
    {
        await _chat.ClearHistoryAsync(GetUserId(), courseId);
        return NoContent();
    }
}
