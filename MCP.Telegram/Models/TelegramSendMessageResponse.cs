using System.Text.Json.Serialization;

namespace MCP.Telegram.Models;

internal sealed record TelegramSendMessageResponse(
    [property: JsonPropertyName("ok")] bool Ok,
    [property: JsonPropertyName("result")] TelegramSentMessage? Result,
    [property: JsonPropertyName("description")] string? Description);

internal sealed record TelegramSentMessage(
    [property: JsonPropertyName("message_id")] long MessageId);