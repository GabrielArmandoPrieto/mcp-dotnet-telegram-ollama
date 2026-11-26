using MCP.API.Services;
using MCP.API.Tools;
using MCP.Business.Interfaces;
using MCP.Telegram.DependencyInjection;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);


var botToken = builder.Configuration["Telegram:BotToken"];
var hasTelegramCredentials = !string.IsNullOrWhiteSpace(botToken) &&
                             !botToken.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

if (hasTelegramCredentials)
{
    builder.Services.AddTelegramNotificationChannel(builder.Configuration);
}
else
{
    builder.Services.AddScoped<INotificationService, ConsoleNotificationService>();
}

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<NotificationTools>();

var app = builder.Build();

app.MapMcp("/mcp");

app.Run();