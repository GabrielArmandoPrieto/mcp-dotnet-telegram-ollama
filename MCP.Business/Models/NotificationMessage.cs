namespace MCP.Business.Models;

public sealed record NotificationMessage(
    string Text,
    long? RecipientId = null,
    string? ParseMode = null);