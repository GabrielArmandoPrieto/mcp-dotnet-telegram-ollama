using System.Net.Http.Json;
using MCP.Business.Interfaces;
using MCP.Business.Models;
using MCP.Telegram.Configuration;
using MCP.Telegram.Models;
using Microsoft.Extensions.Options;

namespace MCP.Telegram.Services;

public sealed class TelegramNotificationChannel(
    HttpClient httpClient,
    IOptions<TelegramOptions> options) : INotificationChannel
{
    public string ChannelName => "Telegram";

    #region [ Private Members ]
    private readonly HttpClient _httpClient = httpClient
        ?? throw new ArgumentNullException(nameof(httpClient));

    private readonly TelegramOptions _options = options?.Value
        ?? throw new ArgumentNullException(nameof(options)); 
    #endregion

    #region [ SendAsync ]
    public async Task<NotificationResult> SendAsync(
    NotificationMessage message,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.BotToken))
        {
            return NotificationResult.Fail("Telegram BotToken is not configured.");
        }

        long? targetChatId = message.RecipientId ?? _options.DefaultChatId;
        if (targetChatId is null or <= 0)
        {
            return NotificationResult.Fail("A valid Telegram ChatId is required.");
        }

        var url = $"https://api.telegram.org/bot{_options.BotToken}/sendMessage";

        var payload = new Dictionary<string, object?>
        {
            ["chat_id"] = targetChatId.Value,
            ["text"] = message.Text
        };

        if (!string.IsNullOrWhiteSpace(message.ParseMode))
        {
            payload["parse_mode"] = message.ParseMode;
        }

        try
        {
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                url,
                payload,
                cancellationToken);

            TelegramSendMessageResponse? telegramResponse = await response.Content
                .ReadFromJsonAsync<TelegramSendMessageResponse>(cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode || telegramResponse is null || !telegramResponse.Ok)
            {
                string errorDetail = telegramResponse?.Description
                    ?? $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";

                return NotificationResult.Fail($"Telegram error: {errorDetail}");
            }

            long messageId = telegramResponse.Result?.MessageId ?? 0;
            return NotificationResult.Ok(messageId);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return NotificationResult.Fail($"Unexpected error calling Telegram API: {ex.Message}");
        }
    } 
    #endregion
}