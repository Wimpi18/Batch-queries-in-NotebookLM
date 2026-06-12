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
    public class NotebookLmWrapper : INotebookLmClient, IAsyncDisposable
    {
        private readonly string _serverPath;
        private readonly string _authPath;
        private StdioClientTransport? _transport;
        private McpClient? _client;

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="NotebookLmWrapper"/>.
        /// </summary>
        /// <param name="serverPath">Ruta del ejecutable del servidor MCP.</param>
        /// <param name="authPath">Ruta del ejecutable del autenticador.</param>
        public NotebookLmWrapper(string serverPath, string authPath)
        {
            _serverPath = serverPath ?? throw new ArgumentNullException(nameof(serverPath));
            _authPath = authPath ?? throw new ArgumentNullException(nameof(authPath));
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            Console.WriteLine("Iniciando el servidor MCP de NotebookLM...");

            // Configurar el transporte stdio hacia el ejecutable de python/mcp
            _transport = new StdioClientTransport(
                new StdioClientTransportOptions
                {
                    Command = _serverPath,
                    Arguments = Array.Empty<string>(),
                }
            );

            Console.WriteLine("Estableciendo la conexión con el cliente MCP...");
            _client = await McpClient.CreateAsync(_transport, cancellationToken: cancellationToken);
            Console.WriteLine("Conexión MCP establecida exitosamente.");
        }

        /// <summary>
        /// Lista todas las libretas de NotebookLM.
        /// </summary>
        public async Task<string> ListNotebooksAsync(
            int maxResults = 100,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?> { ["max_results"] = maxResults };

            Console.WriteLine("Llamando a la herramienta 'notebook_list'...");
            return await CallToolWithAuthRetryAsync("notebook_list", arguments, cancellationToken);
        }

        /// <summary>
        /// Consulta una libreta de NotebookLM utilizando las fuentes existentes.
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

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_query' para la libreta: {notebookId}..."
            );
            return await CallToolWithAuthRetryAsync("notebook_query", arguments, cancellationToken);
        }

        /// <summary>
        /// Crea una nueva libreta.
        /// </summary>
        public async Task<string> CreateNotebookAsync(
            string title,
            CancellationToken cancellationToken = default
        )
        {
            var arguments = new Dictionary<string, object?> { ["title"] = title };

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_create' con título: '{title}'..."
            );
            return await CallToolWithAuthRetryAsync(
                "notebook_create",
                arguments,
                cancellationToken
            );
        }

        /// <summary>
        /// Agrega una URL (sitio web o YouTube) como fuente a una libreta.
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

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_add_url' para agregar fuente: '{url}'..."
            );
            return await CallToolWithAuthRetryAsync(
                "notebook_add_url",
                arguments,
                cancellationToken
            );
        }

        /// <summary>
        /// Recarga los tokens de autenticación desde el disco o memoria caché en el servidor MCP.
        /// </summary>
        public async Task<string> RefreshAuthAsync(CancellationToken cancellationToken = default)
        {
            EnsureInitialized();
            var arguments = new Dictionary<string, object?>();
            Console.WriteLine(
                "Llamando a la herramienta 'refresh_auth' para actualizar las credenciales..."
            );
            var result = await _client!.CallToolAsync(
                "refresh_auth",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
        }

        /// <summary>
        /// Envía una llamada a herramienta MCP con soporte de reintento automático interactivo en caso de error de autenticación.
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

                if (result.IsError == true && IsAuthError(textResult))
                {
                    bool authSuccess = await HandleAuthErrorInteractiveAsync(cancellationToken);
                    if (authSuccess)
                    {
                        // Intentar recargar credenciales en el servidor MCP
                        await RefreshAuthAsync(cancellationToken);

                        // Reintentar la llamada original
                        Console.WriteLine($"Reintentando llamar a '{toolName}'...");
                        result = await _client.CallToolAsync(
                            toolName,
                            arguments,
                            cancellationToken: cancellationToken
                        );
                        return ExtractTextFromResult(result);
                    }
                }

                return textResult;
            }
            catch (Exception ex) when (IsAuthError(ex.Message))
            {
                bool authSuccess = await HandleAuthErrorInteractiveAsync(cancellationToken);
                if (authSuccess)
                {
                    // Intentar recargar credenciales en el servidor MCP
                    await RefreshAuthAsync(cancellationToken);

                    // Reintentar la llamada original
                    Console.WriteLine($"Reintentando llamar a '{toolName}'...");
                    var result = await _client!.CallToolAsync(
                        toolName,
                        arguments,
                        cancellationToken: cancellationToken
                    );
                    return ExtractTextFromResult(result);
                }
                throw;
            }
        }

        /// <summary>
        /// Determina si un mensaje de error está relacionado con problemas de autenticación.
        /// </summary>
        private bool IsAuthError(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            return text.Contains("No authentication found", StringComparison.OrdinalIgnoreCase)
                || text.Contains("auth", StringComparison.OrdinalIgnoreCase)
                || text.Contains("cookie", StringComparison.OrdinalIgnoreCase)
                || text.Contains("token", StringComparison.OrdinalIgnoreCase)
                || text.Contains("login", StringComparison.OrdinalIgnoreCase)
                || text.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Maneja un error de autenticación interactuando con el usuario para iniciar el asistente de inicio de sesión.
        /// </summary>
        private async Task<bool> HandleAuthErrorInteractiveAsync(
            CancellationToken cancellationToken
        )
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine();
            Console.WriteLine("⚠️ ERROR DE AUTENTICACIÓN DETECTADO:");
            Console.WriteLine(
                "El servidor de NotebookLM MCP indica que no hay credenciales activas o estas han expirado."
            );
            Console.ResetColor();

            if (Console.IsInputRedirected)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "No se puede iniciar el proceso interactivo porque la entrada de consola está redireccionada."
                );
                Console.ResetColor();
                return false;
            }

            Console.Write(
                "¿Deseas iniciar el proceso de autenticación interactiva ahora mismo? (S/N): "
            );
            string? response = Console.ReadLine();
            if (
                string.IsNullOrEmpty(response)
                || (
                    !response.Trim().Equals("S", StringComparison.OrdinalIgnoreCase)
                    && !response.Trim().Equals("y", StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                Console.WriteLine("Autenticación cancelada por el usuario.");
                return false;
            }

            string authPath = GetAuthExecutablePath();
            Console.WriteLine($"Iniciando autenticador en: '{authPath}'...");

            try
            {
                // Configurar proceso para que se ejecute en la misma consola
                using var process = new System.Diagnostics.Process();
                process.StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = authPath,
                    Arguments = "--file", // Modo recomendado que guía al usuario
                    UseShellExecute = false,
                    CreateNoWindow = false,
                };

                process.Start();
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("[✓] Autenticación completada con éxito.");
                    Console.ResetColor();
                    return true;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(
                        $"Error: El autenticador terminó con código de salida: {process.ExitCode}"
                    );
                    Console.ResetColor();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error al intentar iniciar el autenticador: {ex.Message}");
                Console.ResetColor();
                return false;
            }
        }

        /// <summary>
        /// Obtiene la ruta física configurada para el ejecutable del autenticador de NotebookLM MCP.
        /// </summary>
        private string GetAuthExecutablePath()
        {
            return _authPath;
        }

        /// <summary>
        /// Extrae de forma segura el contenido de texto de un CallToolResult utilizando reflexión y JSON.
        /// </summary>
        private string ExtractTextFromResult(CallToolResult result)
        {
            if (result == null)
                return string.Empty;

            if (result.IsError == true)
                Console.WriteLine(
                    "Advertencia: El servidor MCP reportó un error durante la ejecución de la herramienta."
                );

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            string rawText = string.Empty;

            // Si hay contenido estructurado, intentamos imprimirlo o considerarlo
            if (result.StructuredContent.HasValue)
                rawText = JsonSerializer.Serialize(result.StructuredContent.Value, jsonOptions);
            // Recorrer los bloques de contenido (ContentBlocks)
            else if (result.Content != null)
            {
                var textParts = new List<string>();
                foreach (var block in result.Content)
                {
                    if (block == null)
                        continue;

                    // Usar reflexión para encontrar cualquier propiedad tipo string que contenga el texto (usualmente 'Text')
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

                    // Como alternativa de respaldo, buscar propiedades de tipo string o serializar el bloque completo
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
                        // Si no se encuentra propiedad de texto directa, serializar el bloque
                        textParts.Add(JsonSerializer.Serialize(block, jsonOptions));
                    }
                }

                if (textParts.Count > 0)
                    rawText = string.Join(Environment.NewLine, textParts);
            }
            else
                rawText = "No se recibió contenido legible del servidor MCP.";

            // Desescapar secuencias Unicode literales (\uXXXX) si el servidor las devolvió crudas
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
                    "El wrapper de NotebookLM no está inicializado. Llama a InitializeAsync() primero."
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
