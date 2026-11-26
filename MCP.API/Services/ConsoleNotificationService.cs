using MCP.Business.Interfaces;
using MCP.Business.Models;
using Microsoft.Extensions.Logging;

namespace MCP.API.Services;

public sealed class ConsoleNotificationService(ILogger<ConsoleNotificationService> logger) : INotificationService
{
    #region [ SendNotificationAsync ]
    public Task<NotificationResult> SendNotificationAsync(string text, long? recipientId = null, string? parseMode = null, CancellationToken cancellationToken = default)
    {
        return SendAsync(new(text, recipientId), false, cancellationToken);
    }
    #endregion

    #region [ SendUrgentNotificationAsync ]
    public Task<NotificationResult> SendUrgentNotificationAsync(string text, long? recipientId = null, CancellationToken cancellationToken = default)
    {
        return SendAsync(new(text, recipientId), true, cancellationToken);
    } 
    #endregion

    #region [ SendAsync ]
    private Task<NotificationResult> SendAsync(NotificationMessage message, bool isUrgent, CancellationToken cancellationToken = default)
    {
        var priorityLabel = isUrgent ? "URGENT" : "STANDARD";

        logger.LogInformation(
            "[DEMO MODE - Telegram Dry-Run] [{Priority}] Simulated delivery -> Text: \"{Text}\"",
            priorityLabel,
            message.Text);

        return Task.FromResult(new NotificationResult(
            IsSuccess: true,
            ExternalMessageId: Random.Shared.Next(1000, 9999)
        ));
    } 
    #endregion
}