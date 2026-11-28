namespace Zameel.Application.Interfaces;

public interface IChatNotifier
{
    Task NotifyUserAsync(Guid targetUserId, string eventType, object payload, CancellationToken cancellationToken = default);
}
