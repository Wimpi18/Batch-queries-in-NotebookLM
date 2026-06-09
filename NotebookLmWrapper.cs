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
        private StdioClientTransport? _transport;
        private McpClient? _client;

        public NotebookLmWrapper(string serverPath)
        {
            _serverPath = serverPath ?? throw new ArgumentNullException(nameof(serverPath));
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
            EnsureInitialized();

            var arguments = new Dictionary<string, object?> { ["max_results"] = maxResults };

            Console.WriteLine("Llamando a la herramienta 'notebook_list'...");
            var result = await _client!.CallToolAsync(
                "notebook_list",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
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
            EnsureInitialized();

            var arguments = new Dictionary<string, object?>
            {
                ["notebook_id"] = notebookId,
                ["query"] = query,
            };

            if (sourceIds != null)
            {
                arguments["source_ids"] = sourceIds;
            }
            if (conversationId != null)
            {
                arguments["conversation_id"] = conversationId;
            }
            if (timeout.HasValue)
            {
                arguments["timeout"] = timeout.Value;
            }

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_query' para la libreta: {notebookId}..."
            );
            var result = await _client!.CallToolAsync(
                "notebook_query",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
        }

        /// <summary>
        /// Crea una nueva libreta.
        /// </summary>
        public async Task<string> CreateNotebookAsync(
            string title,
            CancellationToken cancellationToken = default
        )
        {
            EnsureInitialized();

            var arguments = new Dictionary<string, object?> { ["title"] = title };

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_create' con título: '{title}'..."
            );
            var result = await _client!.CallToolAsync(
                "notebook_create",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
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
            EnsureInitialized();

            var arguments = new Dictionary<string, object?>
            {
                ["notebook_id"] = notebookId,
                ["url"] = url,
            };

            Console.WriteLine(
                $"Llamando a la herramienta 'notebook_add_url' para agregar fuente: '{url}'..."
            );
            var result = await _client!.CallToolAsync(
                "notebook_add_url",
                arguments,
                cancellationToken: cancellationToken
            );
            return ExtractTextFromResult(result);
        }

        /// <summary>
        /// Extrae de forma segura el contenido de texto de un CallToolResult utilizando reflexión y JSON.
        /// </summary>
        private string ExtractTextFromResult(CallToolResult result)
        {
            if (result == null)
                return string.Empty;

            if (result.IsError == true)
            {
                Console.WriteLine(
                    "Advertencia: El servidor MCP reportó un error durante la ejecución de la herramienta."
                );
            }

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            string rawText = string.Empty;

            // Si hay contenido estructurado, intentamos imprimirlo o considerarlo
            if (result.StructuredContent.HasValue)
            {
                rawText = JsonSerializer.Serialize(result.StructuredContent.Value, jsonOptions);
            }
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
                {
                    rawText = string.Join(Environment.NewLine, textParts);
                }
            }
            else
            {
                rawText = "No se recibió contenido legible del servidor MCP.";
            }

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
            {
                _transport = null;
            }
            GC.SuppressFinalize(this);
        }
    }
}
