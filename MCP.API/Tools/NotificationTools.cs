using System.ComponentModel;
using MCP.API.Services;
using MCP.Business.Interfaces;
using ModelContextProtocol.Server;

namespace MCP.API.Tools;

[McpServerToolType]
public sealed class NotificationTools(INotificationService notificationService)
{
    #region [ SendTelegramNotificationAsync ]
    /// <summary>
    /// Sends a notification message via Telegram using the configured notification service.
    /// </summary>
    /// <param name="text">Message text to send to Telegram.</param>
    /// <param name="recipientId">Optional target Telegram chat ID. Uses the configured default chat ID if omitted.</param>
    /// <param name="cancellationToken">Cancellation token for the asynchronous operation.</param>
    /// <returns>A status message indicating whether the notification was sent or failed.</returns>
    [McpServerTool(Name = "send_telegram_notification")]
    [Description("Sends a standard notification message via Telegram. Only use this when the user explicitly requests sending a notification or message.")]
    public async Task<string> SendTelegramNotificationAsync(
        [Description("Message text to send to Telegram.")] string text,
        [Description("Optional target Telegram chat ID. Uses the configured default chat ID if omitted.")] long? recipientId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await notificationService.SendNotificationAsync(
            text,
            recipientId,
            cancellationToken: cancellationToken);

        var demoPrefix = notificationService is ConsoleNotificationService
            ? "[DEMO MODE - Simulated Telegram Delivery] "
            : string.Empty;

        return result.IsSuccess
            ? $"{demoPrefix}Notification sent successfully. MessageId: {result.ExternalMessageId}"
            : $"Failed to send notification: {result.ErrorMessage}";
    }
    #endregion

    #region [ SendUrgentNotificationAsync ]
    /// <summary>
    /// Sends an urgent high-priority notification message via Telegram.
    /// </summary>
    /// <param name="text">Urgent alert message text to send.</param>
    /// <param name="recipientId">Optional target Telegram chat ID. Uses the configured default chat ID if omitted.</param>
    /// <param name="cancellationToken">Cancellation token for the asynchronous operation.</param>
    /// <returns>A status message indicating whether the urgent notification was sent or failed.</returns>
    [McpServerTool(Name = "send_urgent_notification")]
    [Description("Sends an urgent high-priority alert notification. Only use this when the user explicitly asks for an urgent or critical alert.")]
    public async Task<string> SendUrgentNotificationAsync(
        [Description("Urgent alert message text to send.")] string text,
        [Description("Optional target Telegram chat ID. Uses the configured default chat ID if omitted.")] long? recipientId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await notificationService.SendUrgentNotificationAsync(
            text,
            recipientId,
            cancellationToken: cancellationToken);

        var demoSuffix = notificationService is ConsoleNotificationService
            ? " (Demo mode: no real Telegram message was sent)"
            : string.Empty;

        return result.IsSuccess
            ? $"Urgent notification sent successfully. MessageId: {result.ExternalMessageId}{demoSuffix}"
            : $"Failed to send urgent notification: {result.ErrorMessage}";
    }
    #endregion
}