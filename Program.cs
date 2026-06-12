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
    /// Application entry point for batch query automation in NotebookLM.
    /// </summary>
    class Program
    {
        /// <summary>
        /// Main execution method.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=================================================");
            Console.WriteLine("     NotebookLM Automation Script in C#          ");
            Console.WriteLine("=================================================");
            Console.WriteLine();

            // Parse command-line arguments and run the application
            await Parser
                .Default.ParseArguments<CommandLineOptions>(args)
                .WithParsedAsync(RunOptionsAsync);

            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            if (!Console.IsInputRedirected)
            {
                Console.ReadKey();
            }
        }

        /// <summary>
        /// Runs the main execution flow with parsed CLI options.
        /// </summary>
        /// <param name="options">The parsed command-line options.</param>
        static async Task RunOptionsAsync(CommandLineOptions options)
        {
            // Load environment variables from local .env file (SRP)
            EnvLoader.Load(".env");

            string? serverPath = Environment.GetEnvironmentVariable("NOTEBOOKLM_SERVER_PATH");
            if (string.IsNullOrEmpty(serverPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: The environment variable 'NOTEBOOKLM_SERVER_PATH' is not defined or is empty."
                );
                Console.WriteLine(
                    "Please ensure that the .env file exists and contains the NOTEBOOKLM_SERVER_PATH variable."
                );
                Console.ResetColor();
                return;
            }

            // Process Hijacking Mitigation: Validate that the server executable physically exists on disk
            if (!File.Exists(serverPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"Error: The specified server executable does not exist at path: '{serverPath}'"
                );
                Console.WriteLine("Please verify the NOTEBOOKLM_SERVER_PATH in your .env file.");
                Console.ResetColor();
                return;
            }

            string? notebookId = Environment.GetEnvironmentVariable("ID_NOTEBOOK");
            if (string.IsNullOrEmpty(notebookId))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: The environment variable 'ID_NOTEBOOK' is not defined or is empty."
                );
                Console.WriteLine(
                    "Please ensure that the .env file exists and contains the ID_NOTEBOOK variable."
                );
                Console.ResetColor();
                return;
            }

            string? authPath = Environment.GetEnvironmentVariable("NOTEBOOKLM_AUTH_PATH");
            if (string.IsNullOrEmpty(authPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "Error: The environment variable 'NOTEBOOKLM_AUTH_PATH' is not defined or is empty."
                );
                Console.WriteLine(
                    "Please ensure that the .env file exists and contains the NOTEBOOKLM_AUTH_PATH variable."
                );
                Console.ResetColor();
                return;
            }

            // Validate that the authenticator executable physically exists on disk
            if (!File.Exists(authPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"Error: The specified authenticator executable does not exist at path: '{authPath}'"
                );
                Console.WriteLine("Please verify the NOTEBOOKLM_AUTH_PATH in your .env file.");
                Console.ResetColor();
                return;
            }

            Console.WriteLine($"Using server path: '{serverPath}'");
            Console.WriteLine($"Using authenticator path: '{authPath}'");
            Console.WriteLine($"Selected strategy: '{options.Strategy}'");
            Console.WriteLine();

            // Resolve query strategy based on arguments
            IQueryProviderStrategy strategy;
            if (options.Strategy.Equals("topics", StringComparison.OrdinalIgnoreCase))
            {
                strategy = new DefaultTopicsQueryStrategy(
                    TopicsConfig.Topics,
                    PromptConfig.BasePrompt
                );
            }
            else if (options.Strategy.Equals("book", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"Loading book config from: '{options.ConfigPath}'");
                strategy = new BookChaptersQueryStrategy(
                    options.ConfigPath,
                    PromptConfig.BookChapterPromptTemplate
                );
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(
                    $"Warning: Unknown strategy '{options.Strategy}'. Falling back to 'topics' by default."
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
                // Initialize the client
                await notebookClient.InitializeAsync();
                Console.WriteLine();

                // Execute batch processing
                await processor.ProcessBatchAsync(notebookId);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Critical error during script execution: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }
        }
    }
}
