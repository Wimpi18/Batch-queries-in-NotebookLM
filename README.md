# Batch Query Automation for NotebookLM in C#

This project is a C# automation tool designed to interact with Google NotebookLM via the **Model Context Protocol (MCP)**. It enables you to perform sequential batch queries on a specific notebook and automatically saves the results as formatted Markdown files in an organized directory.

The application is built in compliance with SOLID principles and leverages design patterns like **Strategy** to provide extensibility for query generation from multiple sources via command-line arguments.

---

## Key Features

- **Batch Query Processing**: Automatically query multiple topics sequentially without manual intervention.
- **Strategy Pattern**: Extensible architecture to easily switch between query providers (comes with a default topics-based strategy and is ready for filesystem/external sources).
- **Interactive Authentication**: Automatically detects authentication failures (expired session or missing cookies), prompts the user, runs the Python login assistant directly in the same console window, and transparently retries the failed operation upon completion.
- **Process & Input Validation**: Hardened against process hijacking and Path Traversal vulnerabilities by physically validating paths prior to execution.

---

## Prerequisites

### 1. .NET 10 SDK
Ensure the .NET 10 SDK is installed on your development machine.

### 2. NotebookLM MCP Server (Python)
This application relies on the unofficial community-developed MCP server to interact with NotebookLM.
- **Repository**: [jacob-bd/notebooklm-mcp-cli](https://github.com/jacob-bd/notebooklm-mcp-cli)
- **Installation**: It is recommended to install the server globally using `uv` or `pip`:
  ```bash
  # Recommended installation via uv
  uv tool install notebooklm-mcp-cli

  # Alternative installation via pip
  pip install notebooklm-mcp-cli
  ```

---

## Configuration (How-to Guide)

1. Duplicate the `.env.example` template file in the root directory and rename it to `.env`:
   ```bash
   copy .env.example .env
   ```
2. Open the `.env` file and set the actual values for the configuration variables:

| Variable | Description | Example Value |
| :--- | :--- | :--- |
| **`NOTEBOOKLM_SERVER_PATH`** | Absolute path to the MCP server executable. | `C:\Users\<User>\AppData\Roaming\Python\Python314\Scripts\notebooklm-mcp.exe` |
| **`NOTEBOOKLM_AUTH_PATH`** | Absolute path to the auth assistant executable. | `C:\Users\<User>\AppData\Roaming\Python\Python314\Scripts\notebooklm-mcp-auth.exe` |
| **`ID_NOTEBOOK`** | Unique UUID of your NotebookLM notebook. | `b4bf0ade-8530-4c55-88e5-985cf57d0733` |

> [!TIP]
> You can retrieve the **`ID_NOTEBOOK`** by opening your notebook on [NotebookLM](https://notebooklm.google.com/) and copying the alphanumeric string at the end of the URL from your browser's address bar: `https://notebooklm.google.com/notebook/<YOUR_NOTEBOOK_ID>`.

---

## Quick Start (Tutorial)

### 1. Build the Project
Restore NuGet packages and compile the project by running:
```bash
dotnet build
```

### 2. Run CLI Help
The script uses `CommandLineParser` to handle CLI arguments. You can view the available options by running:
```bash
dotnet run -- --help
```

### 3. Run Batch Processing
Run the application with the default strategy (`topics`, which uses the list defined in `TopicsConfig.cs`):
```bash
# Run with default options (implicitly selects topics strategy)
dotnet run

# Or explicitly select the strategy
dotnet run -- --strategy topics
```

All responses from NotebookLM will be sanitized and saved inside the `Outputs/` directory as `.md` files named after each topic.

---

## Interactive Authentication Flow (Explanation)

Since NotebookLM does not have an official API, the MCP server automates browser actions using your Chrome profile cookies. When cookies expire or if you run the script for the first time, an authentication error will occur.

This application handles authentication recovery gracefully:

```mermaid
graph TD
    A[C# sends query to NotebookLM] --> B{Auth error?}
    B -- No --> C[Save Markdown to Outputs/]
    B -- Yes (IsAuthError) --> D[Suspend batch & prompt in console]
    D --> E{Confirm auth? Y/N}
    E -- No (N) --> F[Exit execution with error]
    E -- Yes (Y) --> G[Launch notebooklm-mcp-auth.exe --file]
    G --> H[User interacts with Python CLI in same window]
    H --> I{Success?}
    I -- No --> F
    I -- Yes --> J[C# calls refresh_auth via MCP]
    J --> K[Retry original query]
    K --> C
```

1. **Detection**: During any tool call, the client wrapper intercepts errors containing authentication keywords (e.g. `unauthorized`, `cookie`, `token`, `auth`, `login` or `No authentication found`).
2. **Interactive Prompt**: It suspends the batch and prompts you: `Do you want to start the interactive authentication process now? (Y/N): `.
3. **Session Refresh**: If confirmed, it spawns `notebooklm-mcp-auth.exe --file` in the current terminal window. The interactive Python tool guides you to copy cookies from Chrome and import them.
4. **Automatic Resume**: Once the authenticator exits successfully (code `0`), C# calls the MCP `refresh_auth` tool to reload the new cookies, and instantly retries the query that failed, seamlessly resuming the batch.

---

## Architecture & Extensibility (Explanation & Reference)

The batch processing loop is decoupled from the prompt source using the **Strategy Pattern**:

```
           ┌───────────────────────┐
           │  BatchQueryProcessor  │
           └───────────┬───────────┘
                       │ (uses)
                       ▼
          ┌─────────────────────────┐
          │  IQueryProviderStrategy │
          └────────────┬────────────┘
                       │ (implement)
         ┌─────────────┴─────────────┐
         ▼                           ▼
┌───────────────────────────┐  ┌───────────────────────────┐
│ DefaultTopicsQueryStrategy│  │    [New Strategy]         │
│     (Static C# Topics)    │  │ (e.g. FileSystem, DB)     │
└───────────────────────────┘  └───────────────────────────┘
```

- **`IQueryProviderStrategy`**: The interface that requires a `GetQueriesAsync` method returning a collection of `NotebookQueryItem`s.
- **`DefaultTopicsQueryStrategy`**: Retrieves topics from `TopicsConfig.cs` and formats them using the template in `PromptConfig.cs`.

### How to Add a New Strategy (How-to Guide)

If you want to read prompts from a folder of text files in the future, follow these 3 steps:

1. **Create the Strategy Class**: Create a class implementing `IQueryProviderStrategy` and pass the folder path in the constructor:
   ```csharp
   public class FileSystemQueryStrategy : IQueryProviderStrategy
   {
       private readonly string _folderPath;
       public FileSystemQueryStrategy(string folderPath) => _folderPath = folderPath;

       public async Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(CancellationToken cancellationToken = default)
       {
           // Logic to read files and return NotebookQueryItems
       }
   }
   ```
2. **Define Options in CommandLineOptions**: Add a new option to `CommandLineOptions.cs`:
   ```csharp
   [Option('f', "folder", HelpText = "Path to folder containing query files.")]
   public string FolderPath { get; set; } = "";
   ```
3. **Resolve Strategy in Program.cs**: Modify the `RunOptionsAsync` method in `Program.cs` to resolve the strategy:
   ```csharp
   if (options.Strategy.Equals("filesystem", StringComparison.OrdinalIgnoreCase))
   {
       strategy = new FileSystemQueryStrategy(options.FolderPath);
   }
   ```
