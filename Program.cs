using System;
using System.IO;
using System.Threading.Tasks;
using CommandLine;
using NotebookLMBatch.Configuration;
using NotebookLMBatch.Infrastructure;
using NotebookLMBatch.Interfaces;
using NotebookLMBatch.Services;

namespace NotebookLMBatch
{
    /// <summary>
    /// Punto de entrada de la aplicación para automatización de consultas en lote en NotebookLM.
    /// </summary>
    class Program
    {
        /// <summary>
        /// Método principal de ejecución.
        /// </summary>
        /// <param name="args">Argumentos de la línea de comandos.</param>
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=================================================");
            Console.WriteLine("  Script de Automatización de NotebookLM en C# ");
            Console.WriteLine("=================================================");
            Console.WriteLine();

            // Analizar argumentos de línea de comandos y continuar la ejecución
            await Parser
                .Default.ParseArguments<CommandLineOptions>(args)
                .WithParsedAsync(RunOptionsAsync);

            Console.WriteLine();
            Console.WriteLine("Presiona cualquier tecla para salir...");
            if (!Console.IsInputRedirected)
            {
                Console.ReadKey();
            }
        }

        /// <summary>
        /// Ejecuta el flujo principal con las opciones analizadas.
        /// </summary>
        /// <param name="options">Opciones parseadas de la CLI.</param>
        static async Task RunOptionsAsync(CommandLineOptions options)
        {
            // Cargar variables del archivo .env a través de EnvLoader (SRP)
            EnvLoader.Load(".env");

            string? serverPath = Environment.GetEnvironmentVariable("NOTEBOOKLM_SERVER_PATH");
            if (string.IsNullOrEmpty(serverPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: La variable de entorno 'NOTEBOOKLM_SERVER_PATH' no está definida o está vacía."
                );
                Console.WriteLine(
                    "Por favor, asegúrate de que el archivo .env existe y contiene la variable NOTEBOOKLM_SERVER_PATH."
                );
                Console.ResetColor();
                return;
            }

            // Mitigación Secuestro de Procesos: Validar que el ejecutable del servidor exista físicamente en disco
            if (!File.Exists(serverPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"Error: El ejecutable del servidor especificado no existe en la ruta: '{serverPath}'"
                );
                Console.WriteLine(
                    "Por favor, verifica la ruta de NOTEBOOKLM_SERVER_PATH en tu archivo .env."
                );
                Console.ResetColor();
                return;
            }

            string? notebookId = Environment.GetEnvironmentVariable("ID_NOTEBOOK");
            if (string.IsNullOrEmpty(notebookId))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: La variable de entorno 'ID_NOTEBOOK' no está definida o está vacía."
                );
                Console.WriteLine(
                    "Por favor, asegúrate de que el archivo .env existe y contiene la variable ID_NOTEBOOK."
                );
                Console.ResetColor();
                return;
            }

            string? authPath = Environment.GetEnvironmentVariable("NOTEBOOKLM_AUTH_PATH");
            if (string.IsNullOrEmpty(authPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: La variable de entorno 'NOTEBOOKLM_AUTH_PATH' no está definida o está vacía."
                );
                Console.WriteLine(
                    "Por favor, asegúrate de que el archivo .env existe y contiene la variable NOTEBOOKLM_AUTH_PATH."
                );
                Console.ResetColor();
                return;
            }

            // Validar que el ejecutable del autenticador exista físicamente en disco
            if (!File.Exists(authPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"Error: El ejecutable del autenticador especificado no existe en la ruta: '{authPath}'"
                );
                Console.WriteLine(
                    "Por favor, verifica la ruta de NOTEBOOKLM_AUTH_PATH en tu archivo .env."
                );
                Console.ResetColor();
                return;
            }

            Console.WriteLine($"Usando ruta del servidor: '{serverPath}'");
            Console.WriteLine($"Usando ruta del autenticador: '{authPath}'");
            Console.WriteLine($"Estrategia seleccionada: '{options.Strategy}'");
            Console.WriteLine();

            // Resolver la estrategia según los argumentos
            IQueryProviderStrategy strategy;
            if (options.Strategy.Equals("topics", StringComparison.OrdinalIgnoreCase))
            {
                strategy = new DefaultTopicsQueryStrategy(
                    TopicsConfig.Topics,
                    PromptConfig.BasePrompt
                );
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(
                    $"Advertencia: Estrategia '{options.Strategy}' desconocida. Usando 'topics' por defecto."
                );
                Console.ResetColor();
                strategy = new DefaultTopicsQueryStrategy(
                    TopicsConfig.Topics,
                    PromptConfig.BasePrompt
                );
            }

            await using var notebookClient = new NotebookLmWrapper(serverPath, authPath);
            var resultWriter = new MarkdownFileWriter("Outputs");
            var processor = new BatchQueryProcessor(notebookClient, resultWriter, strategy);

            try
            {
                // Inicializar cliente
                await notebookClient.InitializeAsync();
                Console.WriteLine();

                // Ejecutar procesamiento por lotes
                await processor.ProcessBatchAsync(notebookId);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error crítico en la ejecución del script: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }
        }
    }
}
