using MCP.Business.Interfaces;
using MCP.Business.Models;

namespace MCP.Business.Services;

public sealed class NotificationService(
    INotificationChannel channel,
    long? defaultRecipientId = null) : INotificationService
{
    #region [ Private Members ]
    private readonly INotificationChannel _channel = channel
    ?? throw new ArgumentNullException(nameof(channel));
    #endregion

    #region [ SendNotificationAsync ]
    public async Task<NotificationResult> SendNotificationAsync(
    string text,
    long? recipientId = null,
    string? parseMode = null,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return NotificationResult.Fail("Message text cannot be empty or whitespace.");
        }

        long? resolvedRecipientId = recipientId ?? defaultRecipientId;
        if (resolvedRecipientId is null or <= 0)
        {
            return NotificationResult.Fail("A valid numeric recipient ID is required.");
        }

        var message = new NotificationMessage(
            Text: text.Trim(),
            RecipientId: resolvedRecipientId,
            ParseMode: parseMode);

        return await _channel.SendAsync(message, cancellationToken);
    }
    #endregion

    #region [ SendUrgentNotificationAsync ]
    public Task<NotificationResult> SendUrgentNotificationAsync(
    string text,
    long? recipientId = null,
    CancellationToken cancellationToken = default)
    {
        var formattedUrgentText = $"🚨 *URGENT ALERT*\n{text}";
        return SendNotificationAsync(formattedUrgentText, recipientId, null, cancellationToken);
    } 
    #endregion
}