using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch
{
    /// <summary>
    /// Wrapper for the NotebookLM MCP Client, implementing client connection, authentication retry and tool calling.
    /// </summary>
    public class NotebookLmWrapper : INotebookLmClient, IAsyncDisposable
    {
        private readonly string _serverPath;
        private readonly string _authPath;
        private StdioClientTransport? _transport;
        private McpClient? _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="NotebookLmWrapper"/> class.
        /// </summary>
        /// <param name="serverPath">Path to the MCP server executable.</param>
        /// <param name="authPath">Path to the authenticator executable.</param>
        public NotebookLmWrapper(string serverPath, string authPath)
        {
            _serverPath = serverPath ?? throw new ArgumentNullException(nameof(serverPath));
            _authPath = authPath ?? throw new ArgumentNullException(nameof(authPath));
        }

        /// <inheritdoc />
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            Console.WriteLine("Starting the NotebookLM MCP server...");

            // Set up stdio transport pointing to the python/mcp executable
            _transport = new StdioClientTransport(
                new StdioClientTransportOptions
                {
                    Command = _serverPath,
                    Arguments = Array.Empty<string>(),
                }
            );

            Console.WriteLine("Establishing connection with MCP client...");
            _client = await McpClient.CreateAsync(_transport, cancellationToken: cancellationToken);
            Console.WriteLine("MCP connection successfully established.");
        }

        /// <summary>
        /// Lists all notebooks in NotebookLM.
        /// </summary>
        public async Task<string> ListNotebooksAsync(
            int maxResults = 100,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?> { ["max_results"] = maxResults };

            Console.WriteLine("Calling tool 'notebook_list'...");
            return await CallToolWithAuthRetryAsync("notebook_list", arguments, cancellationToken);
        }

        /// <summary>
        /// Queries a NotebookLM notebook using existing sources.
        /// </summary>
        public async Task<string> QueryNotebookAsync(
            string notebookId,
            string query,
            List<string>? sourceIds = null,
            string? conversationId = null,
            double? timeout = null,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?>
            {
                ["notebook_id"] = notebookId,
                ["query"] = query,
            };

            if (sourceIds != null)
                arguments["source_ids"] = sourceIds;

            if (conversationId != null)
                arguments["conversation_id"] = conversationId;

            if (timeout.HasValue)
                arguments["timeout"] = timeout.Value;

            Console.WriteLine($"Calling tool 'notebook_query' for notebook: {notebookId}...");
            return await CallToolWithAuthRetryAsync("notebook_query", arguments, cancellationToken);
        }

        /// <summary>
        /// Creates a new notebook.
        /// </summary>
        public async Task<string> CreateNotebookAsync(
            string title,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?> { ["title"] = title };

            Console.WriteLine($"Calling tool 'notebook_create' with title: '{title}'...");
            return await CallToolWithAuthRetryAsync(
                "notebook_create",
                arguments,
                cancellationToken
            );
        }

        /// <summary>
        /// Adds a URL (website or YouTube) as a source to a notebook.
        /// </summary>
        public async Task<string> AddUrlSourceAsync(
            string notebookId,
            string url,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?>
            {
                ["notebook_id"] = notebookId,
                ["url"] = url,
            };

            Console.WriteLine($"Calling tool 'notebook_add_url' to add source: '{url}'...");
            return await CallToolWithAuthRetryAsync(
                "notebook_add_url",
                arguments,
                cancellationToken
            );
        }

        /// <inheritdoc />
        public async Task<string> RefreshAuthAsync(CancellationToken cancellationToken = default)
        {
            EnsureInitialized();
            var arguments = new Dictionary<string, object?>();
            Console.WriteLine("Calling tool 'refresh_auth' to update credentials...");
            var result = await _client!.CallToolAsync(
                "refresh_auth",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
        }

        /// <summary>
        /// Sends an MCP tool call with support for interactive automatic retry in case of authentication errors.
        /// </summary>
        private async Task<string> CallToolWithAuthRetryAsync(
            string toolName,
            Dictionary<string, object?> arguments,
            CancellationToken cancellationToken
        )
        {
            EnsureInitialized();

            try
            {
                var result = await _client!.CallToolAsync(
                    toolName,
                    arguments,
                    cancellationToken: cancellationToken
                );
                string textResult = ExtractTextFromResult(result);

                if (IsAuthError(textResult, result.IsError == true))
                {
                    bool authSuccess = await HandleAuthErrorInteractiveAsync(cancellationToken);
                    if (authSuccess)
                    {
                        // Attempt to reload credentials in the MCP server
                        await RefreshAuthAsync(cancellationToken);

                        // Retry the original tool call
                        Console.WriteLine($"Retrying call to '{toolName}'...");
                        result = await _client.CallToolAsync(
                            toolName,
                            arguments,
                            cancellationToken: cancellationToken
                        );
                        return ExtractTextFromResult(result);
                    }
                    else
                    {
                        throw new UnauthorizedAccessException(
                            $"Authentication was cancelled or failed. Cannot proceed with tool call '{toolName}'."
                        );
                    }
                }

                return textResult;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex) when (IsAuthError(ex.Message, true))
            {
                bool authSuccess = await HandleAuthErrorInteractiveAsync(cancellationToken);
                if (authSuccess)
                {
                    // Attempt to reload credentials in the MCP server
                    await RefreshAuthAsync(cancellationToken);

                    // Retry the original tool call
                    Console.WriteLine($"Retrying call to '{toolName}'...");
                    var result = await _client!.CallToolAsync(
                        toolName,
                        arguments,
                        cancellationToken: cancellationToken
                    );
                    return ExtractTextFromResult(result);
                }
                throw new UnauthorizedAccessException(
                    $"Authentication was cancelled or failed: {ex.Message}",
                    ex
                );
            }
        }

        /// <summary>
        /// Determines if an error message is related to authentication issues.
        /// </summary>
        /// <param name="text">The result text or exception message.</param>
        /// <param name="isProtocolError">True if the tool call failed at the protocol level or threw an exception.</param>
        private bool IsAuthError(string text, bool isProtocolError)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            // 1. Strict specific matches (always trigger auth flow, even if tool call succeeded at the protocol level)
            if (
                text.Contains("Authentication expired", StringComparison.OrdinalIgnoreCase)
                || text.Contains("No authentication found", StringComparison.OrdinalIgnoreCase)
                || text.Contains("No cached tokens found", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Profile not found", StringComparison.OrdinalIgnoreCase)
                || text.Contains("ClientAuthenticationError", StringComparison.OrdinalIgnoreCase)
                || text.Contains("AuthenticationError", StringComparison.OrdinalIgnoreCase)
                || text.Contains("nlm login", StringComparison.OrdinalIgnoreCase)
                || text.Contains("notebooklm-mcp-auth", StringComparison.OrdinalIgnoreCase)
                || text.Contains("RPC Error 16", StringComparison.OrdinalIgnoreCase)
                || text.Contains("re-authenticate", StringComparison.OrdinalIgnoreCase)
                || text.Contains("credentials are no longer valid", StringComparison.OrdinalIgnoreCase)
                || text.Contains("NOT LOGGED IN", StringComparison.OrdinalIgnoreCase)
            )
            {
                return true;
            }

            // 2. General matches (only trigger if it was a protocol-level error or exception)
            if (isProtocolError)
            {
                return text.Contains("auth", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("cookie", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("token", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("login", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("unauthorized", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("401", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("403", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>
        /// Handles an authentication error by interacting with the user to launch the login assistant.
        /// </summary>
        private async Task<bool> HandleAuthErrorInteractiveAsync(
            CancellationToken cancellationToken
        )
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine();
            Console.WriteLine("⚠️ AUTHENTICATION REQUIRED / EXPIRED:");
            Console.WriteLine(
                "The NotebookLM MCP server requires active credentials or the session has expired."
            );
            Console.ResetColor();

            if (Console.IsInputRedirected)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Cannot start the interactive process because console input is redirected."
                );
                Console.ResetColor();
                return false;
            }

            Console.WriteLine();
            Console.WriteLine("Select an authentication method:");
            Console.WriteLine("  [1] Automatic Browser Login (nlm login) - Launches Chrome/Edge/Brave and captures session");
            Console.WriteLine("  [2] Manual Cookie Import (nlm login --manual) - Guided DevTools cookie paste");
            Console.WriteLine("  [3] Clear Profile & Re-login (nlm login --clear) - Clears stale cookies and re-authenticates");
            Console.WriteLine("  [4] Cancel");
            Console.Write("Option (1-4) [default: 1]: ");

            string? choice = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(choice))
            {
                choice = "1";
            }

            string authArgs;
            switch (choice)
            {
                case "1":
                    authArgs = "login";
                    break;
                case "2":
                    authArgs = "login --manual";
                    break;
                case "3":
                    authArgs = "login --clear";
                    break;
                case "4":
                case "q":
                case "Q":
                case "N":
                case "n":
                    Console.WriteLine("Authentication cancelled by the user.");
                    return false;
                default:
                    Console.WriteLine("Invalid selection. Authentication cancelled.");
                    return false;
            }

            string authPath = GetAuthExecutablePath();
            Console.WriteLine($"Starting authenticator: '{authPath} {authArgs}'...");
            Console.WriteLine();

            try
            {
                // Run the authenticator in the same console window
                using var process = new System.Diagnostics.Process();
                process.StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = authPath,
                    Arguments = authArgs,
                    UseShellExecute = false,
                    CreateNoWindow = false,
                };

                process.Start();
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine();
                    Console.WriteLine("[✓] Authentication completed successfully.");
                    Console.ResetColor();
                    return true;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine();
                    Console.WriteLine($"Error: Authenticator exited with code: {process.ExitCode}");
                    Console.ResetColor();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error trying to start the authenticator: {ex.Message}");
                Console.ResetColor();
                return false;
            }
        }

        /// <summary>
        /// Gets the configured physical path for the NotebookLM MCP authenticator executable.
        /// </summary>
        private string GetAuthExecutablePath()
        {
            return _authPath;
        }

        /// <summary>
        /// Safely extracts text content from a CallToolResult using reflection and JSON.
        /// </summary>
        private string ExtractTextFromResult(CallToolResult result)
        {
            if (result == null)
                return string.Empty;

            if (result.IsError == true)
                Console.WriteLine(
                    "Warning: The MCP server reported an error during tool execution."
                );

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            string rawText = string.Empty;

            // If structured content is present, serialize it
            if (result.StructuredContent.HasValue)
                rawText = JsonSerializer.Serialize(result.StructuredContent.Value, jsonOptions);
            // Iterate through content blocks
            else if (result.Content != null)
            {
                var textParts = new List<string>();
                foreach (var block in result.Content)
                {
                    if (block == null)
                        continue;

                    // Use reflection to find public string properties named 'Text' (typically present in content blocks)
                    var textProp = block
                        .GetType()
                        .GetProperty(
                            "Text",
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
                        );
                    if (textProp != null)
                    {
                        var val = textProp.GetValue(block) as string;
                        if (!string.IsNullOrEmpty(val))
                        {
                            textParts.Add(val);
                            continue;
                        }
                    }

                    // Fallback to searching all public string properties or serializing the block
                    var stringProps = block
                        .GetType()
                        .GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    bool foundValue = false;
                    foreach (var prop in stringProps)
                    {
                        if (prop.PropertyType == typeof(string) && prop.Name != "Type")
                        {
                            var val = prop.GetValue(block) as string;
                            if (!string.IsNullOrEmpty(val))
                            {
                                textParts.Add(val);
                                foundValue = true;
                                break;
                            }
                        }
                    }

                    if (!foundValue)
                    {
                        textParts.Add(JsonSerializer.Serialize(block, jsonOptions));
                    }
                }

                if (textParts.Count > 0)
                    rawText = string.Join(Environment.NewLine, textParts);
            }
            else
                rawText = "No readable content was received from the MCP server.";

            // Unpack standard MCP envelope { "status": "success", "answer": "..." } if present
            try
            {
                using var doc = JsonDocument.Parse(rawText);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (
                        root.TryGetProperty("status", out var statusProp)
                        && statusProp.GetString() == "success"
                        && root.TryGetProperty("answer", out var answerProp)
                    )
                    {
                        rawText = answerProp.GetString() ?? rawText;
                    }
                }
            }
            catch
            {
                // Not a valid JSON or different structure, fallback to raw text
            }

            // Unescape raw Unicode sequences (\uXXXX) if returned raw by the server
            try
            {
                return Regex.Unescape(rawText);
            }
            catch
            {
                return rawText;
            }
        }

        private void EnsureInitialized()
        {
            if (_client == null)
            {
                throw new InvalidOperationException(
                    "The NotebookLM wrapper is not initialized. Call InitializeAsync() first."
                );
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_client != null)
            {
                await _client.DisposeAsync();
                _client = null;
            }

            if (_transport != null)
                _transport = null;

            GC.SuppressFinalize(this);
        }
    }
}
