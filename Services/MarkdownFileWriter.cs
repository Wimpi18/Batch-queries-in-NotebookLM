using System;
using System.IO;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Writes query results as Markdown files to a specified output directory.
    /// </summary>
    public class MarkdownFileWriter : IResultWriter
    {
        private readonly string _outputDirectory;

        /// <summary>
        /// Initializes a new instance of the <see cref="MarkdownFileWriter"/> class.
        /// </summary>
        /// <param name="outputDirectory">The target directory to save Markdown files.</param>
        public MarkdownFileWriter(string outputDirectory = "Outputs")
        {
            _outputDirectory =
                outputDirectory ?? throw new ArgumentNullException(nameof(outputDirectory));
        }

        /// <inheritdoc />
        public async Task WriteResultAsync(string topicName, string content)
        {
            // Create output directory if it does not exist
            Directory.CreateDirectory(_outputDirectory);

            // Sanitize topic name to generate a safe Windows file name
            string safeFileName =
                string.Join("_", topicName.Split(Path.GetInvalidFileNameChars())) + ".md";
            string outputPath = Path.Combine(_outputDirectory, safeFileName);

            // Path Traversal Mitigation: Ensure the destination path is strictly within the output directory
            string absoluteOutputDir = Path.GetFullPath(_outputDirectory);
            string absoluteOutputPath = Path.GetFullPath(outputPath);
            if (
                !absoluteOutputPath.StartsWith(
                    absoluteOutputDir,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new UnauthorizedAccessException(
                    $"Path Traversal attempt detected: The path '{absoluteOutputPath}' is outside the directory '{absoluteOutputDir}'."
                );
            }

            // Save the response
            await File.WriteAllTextAsync(outputPath, content);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[✓] Saved to: {outputPath}");
            Console.ResetColor();
        }
    }
}
