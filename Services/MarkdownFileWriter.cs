using System;
using System.IO;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    public class MarkdownFileWriter : IResultWriter
    {
        private readonly string _outputDirectory;

        public MarkdownFileWriter(string outputDirectory = "Outputs")
        {
            _outputDirectory =
                outputDirectory ?? throw new ArgumentNullException(nameof(outputDirectory));
        }

        public async Task WriteResultAsync(string topicName, string content)
        {
            // Crear carpeta si no existe
            Directory.CreateDirectory(_outputDirectory);

            // Sanitizar el nombre del tema para generar un nombre de archivo seguro en Windows
            string safeFileName =
                string.Join("_", topicName.Split(Path.GetInvalidFileNameChars())) + ".md";
            string outputPath = Path.Combine(_outputDirectory, safeFileName);

            // Mitigación Path Traversal: Asegurar que la ruta destino esté estrictamente dentro de la carpeta de salida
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
                    $"Intento de Path Traversal detectado: La ruta '{absoluteOutputPath}' está fuera de la carpeta '{absoluteOutputDir}'."
                );
            }

            // Guardar la respuesta
            await File.WriteAllTextAsync(outputPath, content);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[✓] Guardado en: {outputPath}");
            Console.ResetColor();
        }
    }
}
