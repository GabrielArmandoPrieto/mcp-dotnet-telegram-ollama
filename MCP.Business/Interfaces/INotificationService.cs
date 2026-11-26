using MCP.Business.Models;

namespace MCP.Business.Interfaces;

public interface INotificationService
{
    Task<NotificationResult> SendNotificationAsync(
        string text,
        long? recipientId = null,
        string? parseMode = null,
        CancellationToken cancellationToken = default);

    Task<NotificationResult> SendUrgentNotificationAsync(
        string text,
        long? recipientId = null,
        CancellationToken cancellationToken = default);
}