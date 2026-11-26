using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol.Client;
using OllamaSharp;

//----------------------------------------------------------------------------------
// Load configuration from appsettings.json
//----------------------------------------------------------------------------------
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var mcpEndpointRaw = configuration["McpServer:Endpoint"]
    ?? throw new InvalidOperationException("Missing configuration: McpServer:Endpoint");
var startupDelayMs = configuration.GetValue("McpServer:StartupDelayMilliseconds", 3500);

var ollamaEndpointRaw = configuration["Ollama:Endpoint"]
    ?? throw new InvalidOperationException("Missing configuration: Ollama:Endpoint");
var ollamaModel = configuration["Ollama:Model"]
    ?? throw new InvalidOperationException("Missing configuration: Ollama:Model");

var mcpEndpoint = new Uri(mcpEndpointRaw);

//----------------------------------------------------------------------------------
// Wait for MCP.API to finish startup logging before rendering the interactive CLI prompt
//----------------------------------------------------------------------------------
await Task.Delay(startupDelayMs);

await using var mcpClient = await McpClient.CreateAsync(
    new HttpClientTransport(new HttpClientTransportOptions
    {
        Endpoint = mcpEndpoint
    }));

//----------------------------------------------------------------------------------
// Discover remote tools exposed by MCP.API
//----------------------------------------------------------------------------------
#region [ Discover Remote Tools from MCP.API ]
var mcpTools = await mcpClient.ListToolsAsync();
Console.WriteLine($"Discovered tools from MCP.API ({mcpTools.Count}):");
foreach (var tool in mcpTools)
{
    Console.WriteLine($" - {tool.Name}: {tool.Description}");
}
#endregion

//----------------------------------------------------------------------------------
// Initialize Chat Client backed by Ollama and MCP function invocation
//----------------------------------------------------------------------------------
#region [ Initialize Ollama Chat Client ]
IChatClient ollamaBaseClient = new OllamaApiClient(
    new Uri(ollamaEndpointRaw),
    ollamaModel);

IChatClient chatClient = new ChatClientBuilder(ollamaBaseClient)
    .UseFunctionInvocation()
    .Build();

var intentOptions = new ChatOptions
{
    Temperature = 0f
};

var agentOptions = new ChatOptions
{
    Tools = [.. mcpTools]
};
#endregion

Console.WriteLine("\nInteractive MCP Command Interpreter ready.");
Console.WriteLine("Enter a prompt to run, or type 'q' to quit.\n");

//----------------------------------------------------------------------------------
// Loop message prompt input... 
//----------------------------------------------------------------------------------
#region [ Interactive Command Loop ]
while (true)
{
    Console.Write("> ");
    var prompt = Console.ReadLine();

    if (prompt is null)
    {
        break;
    }

    var trimmed = prompt.Trim();

    if (string.Equals(trimmed, "q", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(trimmed, "quit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Exiting MCP Playground...");
        break;
    }

    if (string.IsNullOrWhiteSpace(trimmed))
    {
        continue;
    }

    //----------------------------------------------------------------------------------
    // 1. Deterministic Intent Gate (without tools) to block out-of-scope requests before invoking MCP tools
    //----------------------------------------------------------------------------------
    var intentMessages = new List<ChatMessage>
    {
        new(ChatRole.System, """
            Classify the user's request into a single uppercase letter: O, N, or I.

            - O (Default): Any request, question, or command unrelated to sending a message, notification, or alert.
            - I: ONLY when the user explicitly specifies a messaging platform or channel OTHER than Telegram (such as WhatsApp, Messenger, Slack, Discord, Microsoft Teams, Teams, SMS, email, or phone call) — even if marked URGENT or ALERT.
            - N: When the user instructs to send, deliver, or broadcast a message, notification, or alert via Telegram OR without specifying any platform or channel (Telegram is the default channel).

            Rules:
            - Output strictly one character: "O", "N", or "I".
            - Do not explain, translate, or add punctuation.
            - If another platform is explicitly mentioned, output I.
            - If unrelated to sending messages/notifications, output O.
            - If in doubt, always output O.
            """),
        new(ChatRole.User, trimmed)
    };

    var intentResponse = await chatClient.GetResponseAsync(intentMessages, intentOptions);
    var intentLabel = intentResponse.Text?.Trim().ToUpperInvariant();
    Console.WriteLine($"Detected intent: {intentLabel}");

    if (intentLabel != "N")
    {
        if (intentLabel == "O")
        {
            Console.WriteLine("Final response:\nI don't understand the command.\n");
        }
        else if (intentLabel == "I")
        {
            Console.WriteLine("Final response:\nInvalid Comunication Channel.\n");
        }

        continue;
    }


    //----------------------------------------------------------------------------------
    // 2. Enable MCP tools only when the intent is validated as N
    //----------------------------------------------------------------------------------
    var messages = new List<ChatMessage>
    {
        new(ChatRole.System, """
            You are a notification assistant. Call the appropriate notification tool and summarize the result in one short sentence in the user's language. If the result starts with [DEMO MODE], explicitly state that it was a simulated demo delivery.
            """),
        new(ChatRole.User, trimmed)
    };

    var response = await chatClient.GetResponseAsync(messages, agentOptions);

    var toolResults = response.Messages
        .SelectMany(m => m.Contents.OfType<FunctionResultContent>())
        .Select(c => c.Result?.ToString() ?? string.Empty)
        .ToList();

    var isDemoExecution = toolResults.Any(r =>
        r.Contains("[DEMO MODE", StringComparison.OrdinalIgnoreCase));

    Console.WriteLine($"Final response:\n{response.Text}");
    if (isDemoExecution)
    {
        Console.WriteLine("[Note: Executed in Demo Mode - no real Telegram message was sent.]");
    }

    Console.WriteLine();
} 
#endregion