using Microsoft.AspNetCore.SignalR;
using Zameel.Application.Interfaces;

namespace Zameel.Web.Hubs;

public class SignalRChatNotifier : IChatNotifier
{
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly ILogger<SignalRChatNotifier> _logger;

    public SignalRChatNotifier(IHubContext<ChatHub> hubContext, ILogger<SignalRChatNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyUserAsync(Guid targetUserId, string eventType, object payload, CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.User(targetUserId.ToString()).SendAsync(eventType, payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send real-time notification to user {UserId} with event {EventType}", targetUserId, eventType);
        }
    }
}
