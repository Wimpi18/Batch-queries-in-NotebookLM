using System;
using System.IO;
using System.Threading.Tasks;
using NotebookLMBatch.Configuration;
using NotebookLMBatch.Infrastructure;
using NotebookLMBatch.Services;

namespace NotebookLMBatch
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=================================================");
            Console.WriteLine("  Script de Automatización de NotebookLM en C# ");
            Console.WriteLine("=================================================");
            Console.WriteLine();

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

            Console.WriteLine($"Usando ruta del servidor: '{serverPath}'");
            Console.WriteLine();

            await using var notebookClient = new NotebookLmWrapper(serverPath);
            var resultWriter = new MarkdownFileWriter("Outputs");
            var processor = new BatchQueryProcessor(notebookClient, resultWriter);

            try
            {
                // Inicializar cliente
                await notebookClient.InitializeAsync();
                Console.WriteLine();

                // Ejecutar procesamiento por lotes
                await processor.ProcessBatchAsync(notebookId, TopicsConfig.Topics);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error crítico en la ejecución del script: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }

            Console.WriteLine();
            Console.WriteLine("Presiona cualquier tecla para salir...");
            if (!Console.IsInputRedirected)
            {
                Console.ReadKey();
            }
        }
    }
}
