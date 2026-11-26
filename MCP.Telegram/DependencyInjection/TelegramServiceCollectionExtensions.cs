using MCP.Business.Interfaces;
using MCP.Business.Services;
using MCP.Telegram.Configuration;
using MCP.Telegram.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MCP.Telegram.DependencyInjection;

public static class TelegramServiceCollectionExtensions
{
    #region [ AddTelegramNotificationChannel ]
    public static IServiceCollection AddTelegramNotificationChannel(
    this IServiceCollection services,
    IConfiguration configuration)
    {
        services.Configure<TelegramOptions>(
            configuration.GetSection(TelegramOptions.SectionName));

        services.AddHttpClient<INotificationChannel, TelegramNotificationChannel>();

        services.AddScoped<INotificationService>(sp =>
        {
            var channel = sp.GetRequiredService<INotificationChannel>();
            var telegramOptions = sp.GetRequiredService<IOptions<TelegramOptions>>().Value;
            return new NotificationService(channel, telegramOptions.DefaultChatId);
        });

        return services;
    } 
    #endregion
}