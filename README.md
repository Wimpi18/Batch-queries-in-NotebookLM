# Batch Query Automation for NotebookLM in C#

This project is a C# automation tool designed to interact with Google NotebookLM via the **Model Context Protocol (MCP)**. It enables you to perform sequential batch queries on a specific notebook and automatically saves the results as formatted Markdown files in an organized directory.

The application is built in compliance with SOLID principles, leveraging the **Strategy Pattern** and a **Strategy Factory** to enable seamless extension of query sources without modifying the main execution flow (complying with the Open-Closed Principle).

---

## Key Features

- **Batch Query Processing**: Automatically query multiple topics sequentially without manual intervention.
- **Open-Closed Strategy Factory**: Dynamic factory registration to support new query strategies without changing the application's core logic.
- **Book Chapters Configuration**: Execute queries for structured book chapters loaded from a local JSON file (includes autocomplete schema validation).
- **Multi-Book Learning Roadmap Strategy**: Execute structured, ordered learning roadmaps spanning multiple books, authors, and chapters, automatically sorting generated Markdown files in sequential order.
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

### 1. Environment Settings
Duplicate the `.env.example` template file in the root directory and rename it to `.env`:
```bash
copy .env.example .env
```
Open the `.env` file and set the actual values for the configuration variables:

| Variable | Description | Example Value |
| :--- | :--- | :--- |
| **`NOTEBOOKLM_SERVER_PATH`** | Absolute path to the MCP server executable. | `C:\Users\<User>\AppData\Roaming\Python\Python314\Scripts\notebooklm-mcp.exe` |
| **`NOTEBOOKLM_AUTH_PATH`** | Absolute path to the unified CLI executable (`nlm.exe`). | `C:\Users\<User>\AppData\Roaming\Python\Python314\Scripts\nlm.exe` |
| **`ID_NOTEBOOK`** | Unique UUID of your NotebookLM notebook. | `b4bf0ade-8530-4c55-88e5-985cf57d0733` |

> [!TIP]
> You can retrieve the **`ID_NOTEBOOK`** by opening your notebook on [NotebookLM](https://notebooklm.google.com/) and copying the alphanumeric string at the end of the URL from your browser's address bar: `https://notebooklm.google.com/notebook/<YOUR_NOTEBOOK_ID>`.

### 2. Book Chapters JSON Configuration
When running the `book` strategy, chapters and book metadata are loaded from a local JSON file (default: `book-chapters.json`). 

A JSON Schema (`book-chapters.schema.json`) is provided in the repository to enable validation and autocompletion in modern IDEs.

Ensure your JSON configuration references the schema using the `$schema` key:
```json
{
  "$schema": "./book-chapters.schema.json",
  "bookTitle": "C# 13 and .NET 9 Modern Cross-Platform Development Fundamentals",
  "chapters": [
    {
      "chapterNumber": "7.1",
      "chapterName": "Writing functions"
    },
    {
      "chapterNumber": "7.2",
      "chapterName": "Debugging during development"
    }
  ]
}
```

### 3. Multi-Book Roadmap JSON Configuration
When running the `roadmap` strategy, ordered phases, books, authors, and chapter-by-chapter reading lists are loaded from a local JSON file (default: `roadmap.json`).

A JSON Schema (`roadmap.schema.json`) is provided in the repository to enable validation and autocompletion:
```json
{
  "$schema": "./roadmap.schema.json",
  "roadmapTitle": "Event Sourcing & CQRS Architecture",
  "description": "Learning path across 7 canonical books",
  "phases": [
    {
      "phaseNumber": "Fase 1",
      "phaseName": "El Cambio de Paradigma (De Estado Mutable a Hechos Inmutables)",
      "description": "Introducción al pensamiento centrado en eventos.",
      "objective": "Comprender la separación estricta entre Comandos y Consultas.",
      "practicalApplication": "Modelar movimientos presupuestarios como hechos inmutables.",
      "books": [
        {
          "bookTitle": "Exploring CQRS and Event Sourcing",
          "authors": "Microsoft Patterns & Practices",
          "chapters": [
            {
              "chapterNumber": "Chapter 1",
              "chapterName": "Overview of the Journey"
            },
            {
              "chapterNumber": "Chapter 2",
              "chapterName": "Decomposing the Domain"
            }
          ]
        }
      ]
    }
  ]
}
```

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

### 3. Run Batch Processing Strategies

#### Option A: Run default Topics Strategy
Query static topics specified in `TopicsConfig.cs`:
```bash
# Explicit strategy selection
dotnet run -- --strategy topics
```

#### Option B: Run Book Chapters Strategy
Query structured chapters defined in your JSON config file. This strategy automatically constructs structured queries and prepends book metadata headers to the output Markdown files:
```bash
dotnet run -- --strategy book --config book-chapters.json
```

#### Option C: Run Multi-Book Roadmap Strategy
Query ordered phases and steps spanning multiple books and authors. Output files are prefixed with global sequence numbers (`01 - ...`, `02 - ...`) for natural alphabetical sorting:
```bash
# Run generic roadmap with default roadmap.json
dotnet run -- --strategy roadmap

# Or specify a custom roadmap configuration and output subfolder
dotnet run -- --strategy roadmap --config roadmap.json -o "EventSourcing-Roadmap"
```

#### Option D: Custom Output Subfolder (`-o` / `--output`)
You can specify a subdirectory inside `Outputs/` where Markdown files will be organized and saved:
```bash
# Save to Outputs/CSharp-Fundamentals/
dotnet run -- --strategy book --config book-chapters.json -o "CSharp-Fundamentals"

# Or with topics strategy
dotnet run -- --strategy topics -o "CustomRun"
```

All responses from NotebookLM will be saved inside the `Outputs/` directory (or specified subfolder) as `.md` files named after each topic, chapter, or roadmap step (e.g., `Outputs\EventSourcing-Roadmap\01 - Fase 1 - 1.1 - Event Sourcing and CQRS Foundations.md`).

---

## Interactive Authentication Flow (Explanation)

Since NotebookLM does not have an official API, the MCP server interacts with NotebookLM using your session cookies. When cookies expire or if you run the script for the first time, an authentication error will occur.

This application handles authentication recovery gracefully:

```mermaid
graph TD
    A[C# sends query to NotebookLM] --> B{Auth error?}
    B -- No --> C[Save Markdown to Outputs/]
    B -- Yes (IsAuthError) --> D[Suspend batch & prompt in console]
    D --> E{Choose Auth Mode 1-4}
    E -- Cancel (4) --> F[Exit execution safely]
    E -- Automatic (1) --> G[Launch nlm login]
    E -- Manual (2) --> H[Launch nlm login --manual]
    E -- Clear & Re-login (3) --> I[Launch nlm login --clear]
    G --> J[Browser launches & captures session]
    H --> J
    I --> J
    J --> K{Success?}
    K -- No --> F
    K -- Yes --> L[C# calls refresh_auth via MCP]
    L --> M[Retry original query]
    M --> C
```

1. **Detection**: During any tool call, the client wrapper intercepts errors containing authentication keywords.
2. **Interactive Menu**: It suspends the batch and prompts you with options:
   - `[1] Automatic Browser Login (nlm login)`: Launches Chrome/Edge/Brave and captures cookies automatically.
   - `[2] Manual Cookie Import (nlm login --manual)`: Guided instructions to copy and paste cookies from DevTools Network tab.
   - `[3] Clear Profile & Re-login (nlm login --clear)`: Deletes cached profile data before logging in.
   - `[4] Cancel`: Safely aborts the batch to prevent creating corrupted output files.
3. **Session Refresh**: Once `nlm login` exits successfully (code `0`), C# calls the MCP `refresh_auth` tool to reload the new cookies into the server session, and instantly retries the query that failed, seamlessly resuming the batch.

---

## Architecture & Extensibility (Explanation & Reference)

The batch processing loop is decoupled from the prompt source using the **Strategy Pattern** and a **Strategy Factory**:

```
                       ┌───────────────────────┐
                       │  BatchQueryProcessor  │
                       └───────────┬───────────┘
                                   │ (uses)
                                   ▼
                      ┌─────────────────────────┐
                      │  IQueryProviderStrategy │
                      └────────────┬────────────┘
                                   │ (resolves via factory)
                                   ▼
                      ┌─────────────────────────┐
                      │  IQueryStrategyFactory  │
                      └────────────┬────────────┘
                                   │ (creates)
                      ┌─────────────┼─────────────┐
                      ▼             ▼             ▼
            ┌───────────────────┐ ┌───────────────────┐ ┌───────────────────┐
            │DefaultTopicsQuery │ │BookChaptersQuery  │ │RoadmapQuery       │
            │     Strategy      │ │     Strategy      │ │     Strategy      │
            └───────────────────┘ └───────────────────┘ └───────────────────┘
```

- **`IQueryProviderStrategy`**: Defines the contract for generating lists of queries.
- **`IQueryStrategyFactory` / `QueryStrategyFactory`**: Implements the factory pattern to register and construct strategies dynamically, ensuring the application remains Open-Closed (OCP compliant).

### How to Add a New Strategy (How-to Guide)

To introduce a new strategy (e.g., loading queries from a SQL database or a directory of Markdown files):

1. **Create the Strategy Class**: Create a class implementing `IQueryProviderStrategy`:
   ```csharp
   public class DatabaseQueryStrategy : IQueryProviderStrategy
   {
       private readonly string _connectionString;
       public DatabaseQueryStrategy(string connectionString) => _connectionString = connectionString;

       public async Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(CancellationToken cancellationToken = default)
       {
           // Logic to load queries from DB
       }
   }
   ```

2. **Define Options in CommandLineOptions**: Add a new option to CommandLineOptions.cs:
   ```csharp
   [Option('d', "connection", HelpText = "Database connection string.")]
   public string ConnectionString { get; set; } = "";
   ```

3. **Register in QueryStrategyFactory**: Go to QueryStrategyFactory.cs and register the strategy in the constructor:
   ```csharp
   Register("db", options => new DatabaseQueryStrategy(options.ConnectionString));
   ```

*Note: You do not need to modify Program.cs at all!*
