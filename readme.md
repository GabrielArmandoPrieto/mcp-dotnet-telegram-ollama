# .NET 9 Model Context Protocol (MCP) Notification Server & Local Ollama Client

A clean-architecture **.NET 9** solution demonstrating how to build, expose, and consume **Model Context Protocol (MCP)** tools using **ASP.NET Core**, **Microsoft.Extensions.AI**, and a local **Ollama** LLM (`llama3.2:latest` or higher) with deterministic intent gating and zero-config demo mode.

---

## Architecture Overview

The solution separates MCP tool hosting, domain contracts, external channel integrations, and AI agent orchestration into four decoupled projects:

```text
┌──────────────────────────────────────────────────────────────────────┐
│                        MCP.Playground (CLI Host)                     │
│  • Local LLM via OllamaSharp + Microsoft.Extensions.AI               │
│  • Deterministic Multi-Class Intent Gate (O / N / I)                 │
│  • Automatic Tool Discovery & Function Invocation Loop               │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │ MCP over HTTP / SSE (http://localhost:5183/mcp)
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                         MCP.API (MCP Server)                         │
│  • ModelContextProtocol.AspNetCore Server                            │
│  • Exposes [McpServerTool] endpoints (standard & urgent delivery)    │
│  • Conditional DI: Real Telegram vs. Zero-Config Demo Fallback       │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                       MCP.Business (Core Domain)                     │
│  • Pure abstractions (INotificationService, INotificationChannel)    │
│  • Immutable models (NotificationMessage, NotificationResult)        │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                   MCP.Telegram (Infrastructure Adapter)              │
│  • Strongly-typed HttpClient for Telegram Bot API                    │
│  • Options-pattern configuration (TelegramOptions)                   │
└──────────────────────────────────────────────────────────────────────┘
```

### Project Breakdown

| Project | Role | Key Responsibilities |
| :--- | :--- | :--- |
| **`MCP.Business`** | Core Domain | Defines `INotificationService`, `INotificationChannel`, immutable `record` DTOs, and core delivery orchestration without external SDK dependencies. |
| **`MCP.Telegram`** | Infrastructure | Implements `TelegramNotificationChannel` using `IHttpClientFactory`, `TelegramOptions`, and clean dependency injection extensions. |
| **`MCP.API`** | MCP Server | Hosts the ASP.NET Core MCP endpoint (`/mcp`), registers `NotificationTools`, and automatically switches to `ConsoleNotificationService` when credentials are omitted. |
| **`MCP.Playground`** | MCP Client / Host | Interactive console agent powered by `OllamaApiClient` and `McpClient`, featuring a deterministic intent classifier and `FunctionResultContent` inspection. |

---

## Key Engineering Highlights

* **Zero-Configuration Demo Mode (Dry-Run):** Evaluators can clone and run the full end-to-end MCP pipeline immediately without creating a Telegram bot. When `Telegram:BotToken` is empty or left at its placeholder value (`YOUR_TELEGRAM_BOT_TOKEN`), `MCP.API` automatically registers `ConsoleNotificationService` and flags tool outputs with `[DEMO MODE]`.
* **Deterministic Intent Gate (`O` / `N` / `I`):** Before invoking MCP tools, `MCP.Playground` runs a zero-temperature (`Temperature = 0f`) classification pass to filter out-of-scope prompts (`O`) and unsupported channels like email/SMS/WhatsApp (`I`), preventing unnecessary tool hallucinations on local models.
* **Programmatic Tool Audit:** Instead of relying solely on LLM paraphrasing, the client inspects `FunctionResultContent` inside `ChatResponse.Messages` to deterministically surface demo execution notices in the console.
* **Secret-Safe Configuration:** Production secrets (`Telegram:BotToken` and `Telegram:DefaultChatId`) are kept out of source control and loaded via .NET User Secrets or environment variables.

---

## Tech Stack

* **.NET 9 / C# 13** (ASP.NET Core, `IHttpClientFactory`, Primary Constructors, Sealed Records)
* **Model Context Protocol (`ModelContextProtocol` & `ModelContextProtocol.AspNetCore`)**
* **Microsoft.Extensions.AI** (`IChatClient`, `FunctionInvokingChatClient`, `AIFunction`)
* **Ollama & OllamaSharp** (`llama3.2:latest` or higher with native tool-calling support)
* **Telegram Bot HTTP API**

---

## Prerequisites & Local Setup

### 1. .NET 9 SDK
Install the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later.

### 2. Ollama + Local LLM (`llama3.2:latest` or higher) — *Required*
`MCP.Playground` relies on a local Ollama instance supporting **native function/tool calling**.

1. Download and install [Ollama](https://ollama.com/).
2. Pull **`llama3.2:latest`** (default configured in `MCP.Playground/appsettings.json`) or a newer tool-capable model (e.g., `llama3.3`, `qwen2.5`, `mistral-nemo`):
   ```bash
   ollama pull llama3.2:latest
   ```
3. Verify the Ollama service is running locally on `http://localhost:11434`:
   ```bash
   ollama list
   ```
   *(If you use a different model tag or port, update `Ollama:Model` and `Ollama:Endpoint` inside `MCP.Playground/appsettings.json`).*

---

## Running the Solution (Zero-Config Demo Mode)

Out of the box, no Telegram credentials are required. `MCP.API` automatically boots in **Demo Mode** and simulates Telegram delivery safely.

### Option A: Running via CLI (Two Terminals)

1. Start the MCP Server (`MCP.API`):
   ```bash
   dotnet run --project MCP.API
   ```
   By default, `MCP.Playground` connects to `http://localhost:5183/mcp` (check `MCP.API/Properties/launchSettings.json` and `MCP.Playground/appsettings.json` if you change ports).

2. In a second terminal, launch the Interactive AI Playground (`MCP.Playground`):
   ```bash
   dotnet run --project MCP.Playground
   ```

### Option B: Running via Visual Studio (Shared Multi-Project Launch Profile)

Because Visual Studio defaults to a single startup project on a fresh clone (`.vs/` is excluded from Git), a shared `.slnLaunch` profile is included in the repository so both projects start in the right order (`MCP.API` first, then `MCP.Playground`):

1. Open `MCP.sln` in Visual Studio.
2. In the top toolbar dropdown next to the green **Start (`▶`)** button, select the shared multi-project launch profile (e.g., **`Run MCP Server + Playground`**), **or** right-click the **`MCP`** solution $\rightarrow$ **Configure Startup Projects...**, select **Multiple startup projects**, and choose the shared profile.
3. Press **F5** (or click **Start**) to launch both the MCP server and the interactive CLI host together.

#### Example Prompts to Try

* **Supported Notification (`Intent: N`):**
  > `Send a Telegram message saying "Deployment completed successfully"`
* **Urgent Alert (`Intent: N`):**
  > `Send an urgent alert: Production database CPU exceeded 90%`
* **Unsupported Channel Guardrail (`Intent: I`):**
  > `Send an email to the team with today's report`
* **Out-of-Scope Guardrail (`Intent: O`):**
  > `What is the capital of France?`

Type `q` or `quit` to exit the interactive session.

---

## Optional: Enabling Live Telegram Delivery

To send real notifications to a Telegram chat instead of running in Demo Mode, follow these steps to create a bot and obtain your `BotToken` and `DefaultChatId`:

### Step 1: Create a Telegram Bot via `@BotFather`
1. Open Telegram and search for **`@BotFather`** (verified official account).
2. Start a chat and send the command:
   ```text
   /newbot
   ```
3. Follow the prompts to choose a **display name** (e.g., `My MCP Notifier`) and a unique **username** ending in `bot` (e.g., `my_mcp_notifier_bot`).
4. `@BotFather` will reply with your **HTTP API Bot Token** (formatted like `123456789:ABCdefGHIjklMNOpqrsTUVwxyz`). Copy and keep this token secret.

### Step 2: Obtain Your Conversation `ChatId`
1. Open your newly created bot in Telegram (using the `t.me/<your_bot_username>` link provided by `@BotFather`) and click **Start** (or send any test message like `Hello`).
   * *Note: Telegram bots cannot initiate conversations with users until the user sends at least one message first.*
2. Open the following URL in your browser (replacing `<YOUR_BOT_TOKEN>` with the token from Step 1):
   ```text
   https://api.telegram.org/bot<YOUR_BOT_TOKEN>/getUpdates
   ```
3. Locate the `"chat"` object in the JSON response and copy the numeric **`"id"`** field (positive integer for a private user chat, or negative integer for a group chat):
   ```json
   "chat": {
     "id": 987654321,
     "first_name": "Gabriel",
     "type": "private"
   }
   ```

### Step 3: Store Secrets Locally via .NET User Secrets
Configure your credentials securely without modifying tracked `appsettings.json` files:

```bash
dotnet user-secrets init --project MCP.API
dotnet user-secrets set "Telegram:BotToken" "<YOUR_BOT_TOKEN>" --project MCP.API
dotnet user-secrets set "Telegram:DefaultChatId" "<YOUR_CHAT_ID>" --project MCP.API
```

Restart `MCP.API`—the dependency injection container will detect the configured `BotToken` and automatically switch from `ConsoleNotificationService` to `TelegramNotificationChannel`.

---

## Author

**Gabriel Armando Prieto** — Senior Full-Stack Software Engineer (.NET / C# / Angular / AI Integrations)  
[GitHub: @GabrielArmandoPrieto](https://github.com/GabrielArmandoPrieto)