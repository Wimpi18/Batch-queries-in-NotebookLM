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
                // Fallback attempt: check if nlm.exe exists in the same directory (migration from legacy notebooklm-mcp-auth)
                string? authDir = Path.GetDirectoryName(authPath);
                string nlmCandidate = !string.IsNullOrEmpty(authDir)
                    ? Path.Combine(authDir, "nlm.exe")
                    : "nlm.exe";

                if (File.Exists(nlmCandidate))
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine(
                        $"Note: Legacy auth path '{authPath}' not found, automatically using modern CLI at: '{nlmCandidate}'"
                    );
                    Console.ResetColor();
                    authPath = nlmCandidate;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(
                        $"Error: The specified authenticator executable does not exist at path: '{authPath}'"
                    );
                    Console.WriteLine("Please verify the NOTEBOOKLM_AUTH_PATH in your .env file (points to nlm.exe).");
                    Console.ResetColor();
                    return;
                }
            }

            Console.WriteLine($"Using server path: '{serverPath}'");
            Console.WriteLine($"Using authenticator path: '{authPath}'");
            Console.WriteLine($"Selected strategy: '{options.Strategy}'");

            // Resolve target output directory inside Outputs
            string baseOutputDir = Path.GetFullPath("Outputs");
            string targetOutputDir = string.IsNullOrWhiteSpace(options.OutputFolder)
                ? "Outputs"
                : Path.Combine("Outputs", options.OutputFolder);

            string absoluteTargetOutputDir = Path.GetFullPath(targetOutputDir);
            if (!absoluteTargetOutputDir.StartsWith(baseOutputDir, StringComparison.OrdinalIgnoreCase))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"Error: Path Traversal attempt detected. The specified output path '{options.OutputFolder}' is outside the 'Outputs' folder."
                );
                Console.ResetColor();
                return;
            }

            Console.WriteLine($"Target output directory: '{targetOutputDir}'");
            Console.WriteLine();

            // Resolve query strategy based on arguments using the Strategy Factory (SOLID OCP compliant)
            IQueryStrategyFactory strategyFactory = new QueryStrategyFactory();
            IQueryProviderStrategy strategy = strategyFactory.Create(options);

            await using var notebookClient = new NotebookLmWrapper(serverPath, authPath);
            var resultWriter = new MarkdownFileWriter(targetOutputDir);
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
