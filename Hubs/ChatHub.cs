using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UniLMS.API.Models.DTOs.Chat;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatService _chat;

    public ChatHub(IChatService chat) => _chat = chat;

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId != null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Student joins a course chat room to receive notifications
    /// </summary>
    public async Task JoinCourseRoom(string courseId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"course_{courseId}");
    }

    public async Task LeaveCourseRoom(string courseId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"course_{courseId}");
    }

    /// <summary>
    /// Send a message and receive AI response via WebSocket
    /// </summary>
    public async Task SendMessage(SendMessageDto dto)
    {
        var userId = Guid.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Notify client that processing started
        await Clients.Caller.SendAsync("MessageProcessing", new { status = "processing" });

        try
        {
            var response = await _chat.SendMessageAsync(userId, dto);

            // Send AI response back to the caller
            await Clients.Caller.SendAsync("ReceiveMessage", new
            {
                role = "Bot",
                messageText = response.Response,
                sources = response.Sources,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("MessageError", new { error = ex.Message });
        }
    }
}

/// <summary>
/// Hub for sending real-time notifications to students
/// </summary>
[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId != null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnConnectedAsync();
    }
}
