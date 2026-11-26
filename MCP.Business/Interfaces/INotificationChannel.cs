using MCP.Business.Models;

namespace MCP.Business.Interfaces;

public interface INotificationChannel
{
    string ChannelName { get; }

    Task<NotificationResult> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken = default);
}