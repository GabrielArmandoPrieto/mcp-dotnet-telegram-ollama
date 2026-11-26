namespace MCP.Business.Models;

public sealed record NotificationResult(
    bool IsSuccess,
    long? ExternalMessageId = null,
    string? ErrorMessage = null)
{
    public static NotificationResult Ok(long externalMessageId) =>
        new(true, externalMessageId, null);

    public static NotificationResult Fail(string errorMessage) =>
        new(false, null, errorMessage);
}