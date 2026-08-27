using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Configuration model for a multi-book learning roadmap.
    /// </summary>
    public class RoadmapConfig
    {
        [JsonPropertyName("roadmapTitle")]
        public string RoadmapTitle { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("phases")]
        public List<RoadmapPhaseItem> Phases { get; set; } = new();
    }

    /// <summary>
    /// Represents a phase in a roadmap.
    /// </summary>
    public class RoadmapPhaseItem
    {
        [JsonPropertyName("phaseNumber")]
        public string PhaseNumber { get; set; } = string.Empty;

        [JsonPropertyName("phaseName")]
        public string PhaseName { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("objective")]
        public string? Objective { get; set; }

        [JsonPropertyName("practicalApplication")]
        public string? PracticalApplication { get; set; }

        [JsonPropertyName("books")]
        public List<RoadmapBookItem> Books { get; set; } = new();
    }

    /// <summary>
    /// Represents a book or literary source within a roadmap phase.
    /// </summary>
    public class RoadmapBookItem
    {
        [JsonPropertyName("bookTitle")]
        public string BookTitle { get; set; } = string.Empty;

        [JsonPropertyName("authors")]
        public string? Authors { get; set; }

        [JsonPropertyName("chapters")]
        public List<RoadmapChapterItem> Chapters { get; set; } = new();
    }

    /// <summary>
    /// Represents an individual chapter to study from a book.
    /// </summary>
    public class RoadmapChapterItem
    {
        [JsonPropertyName("chapterNumber")]
        public string ChapterNumber { get; set; } = string.Empty;

        [JsonPropertyName("chapterName")]
        public string ChapterName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Strategy to query NotebookLM using an ordered, multi-book roadmap loaded from a JSON configuration file,
    /// querying chapter by chapter in chronological reading order.
    /// </summary>
    public class RoadmapQueryStrategy(string configPath, string promptTemplate)
        : IQueryProviderStrategy
    {
        private readonly string _configPath = string.IsNullOrWhiteSpace(configPath)
            ? "roadmap.json"
            : configPath;
        private readonly string _promptTemplate =
            promptTemplate ?? throw new ArgumentNullException(nameof(promptTemplate));

        /// <inheritdoc />
        public async Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(
            CancellationToken cancellationToken = default
        )
        {
            // Path Traversal Mitigation: Ensure the path is resolved and validated
            string absolutePath = Path.GetFullPath(_configPath);
            if (!File.Exists(absolutePath))
            {
                throw new FileNotFoundException(
                    $"Roadmap configuration file not found at: '{absolutePath}'",
                    _configPath
                );
            }

            string jsonContent = await File.ReadAllTextAsync(absolutePath, cancellationToken)
                .ConfigureAwait(false);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            RoadmapConfig? roadmapConfig = JsonSerializer.Deserialize<RoadmapConfig>(
                jsonContent,
                options
            );

            if (roadmapConfig == null || string.IsNullOrWhiteSpace(roadmapConfig.RoadmapTitle))
            {
                throw new InvalidOperationException(
                    "Invalid configuration: 'roadmapTitle' must not be empty in roadmap configuration."
                );
            }

            if (roadmapConfig.Phases == null || roadmapConfig.Phases.Count == 0)
            {
                throw new InvalidOperationException(
                    "Invalid configuration: The 'phases' list is empty or missing in roadmap configuration."
                );
            }

            var queries = new List<NotebookQueryItem>();
            int globalStepCounter = 1;

            foreach (var phase in roadmapConfig.Phases)
            {
                if (phase == null || phase.Books == null || phase.Books.Count == 0)
                    continue;

                // Build phase context details string
                var phaseDetailsBuilder = new StringBuilder();
                if (!string.IsNullOrWhiteSpace(phase.Description))
                    phaseDetailsBuilder.AppendLine($"- Descripción de la Fase: {phase.Description}");
                if (!string.IsNullOrWhiteSpace(phase.Objective))
                    phaseDetailsBuilder.AppendLine($"- Objetivo de Aprendizaje: {phase.Objective}");
                if (!string.IsNullOrWhiteSpace(phase.PracticalApplication))
                    phaseDetailsBuilder.AppendLine(
                        $"- Aplicación Práctica: {phase.PracticalApplication}"
                    );

                string phaseDetailsText = phaseDetailsBuilder.ToString().TrimEnd();

                foreach (var book in phase.Books)
                {
                    if (book == null || book.Chapters == null || book.Chapters.Count == 0)
                        continue;

                    string bookWithAuthors = string.IsNullOrWhiteSpace(book.Authors)
                        ? book.BookTitle
                        : $"{book.BookTitle} ({book.Authors})";

                    foreach (var chapter in book.Chapters)
                    {
                        if (
                            chapter == null
                            || (
                                string.IsNullOrWhiteSpace(chapter.ChapterNumber)
                                && string.IsNullOrWhiteSpace(chapter.ChapterName)
                            )
                        )
                        {
                            continue;
                        }

                        string chapterIdentifier = string.IsNullOrWhiteSpace(chapter.ChapterNumber)
                            ? chapter.ChapterName
                            : $"{chapter.ChapterNumber}: \"{chapter.ChapterName}\"";

                        string phaseIdentifier = $"{phase.PhaseNumber}: {phase.PhaseName}";

                        // Format prompt:
                        // {0}: Chapter Name / Number
                        // {1}: Book Title & Authors
                        // {2}: Phase Identifier & Name
                        // {3}: Phase Details (Description, Objective, Practical Application)
                        // {4}: Roadmap Overall Topic
                        string formattedQuery = string.Format(
                            _promptTemplate,
                            chapterIdentifier,
                            bookWithAuthors,
                            phaseIdentifier,
                            phaseDetailsText,
                            roadmapConfig.RoadmapTitle
                        );

                        // File name: "01 - Fase 1 - Book Title - Chapter 1 - Chapter Name"
                        string rawOutputName =
                            $"{globalStepCounter:D2} - {phase.PhaseNumber} - {book.BookTitle} - {chapter.ChapterNumber} - {chapter.ChapterName}";
                        string sanitizedOutputName = SanitizeFileName(rawOutputName);

                        // Markdown Header
                        var headerBuilder = new StringBuilder();
                        headerBuilder.AppendLine($"# Roadmap: {roadmapConfig.RoadmapTitle}");
                        headerBuilder.AppendLine($"## {phase.PhaseNumber}: {phase.PhaseName}");
                        headerBuilder.AppendLine($"### Libro: {bookWithAuthors}");
                        headerBuilder.AppendLine(
                            $"#### Capítulo: {chapter.ChapterNumber} - {chapter.ChapterName}"
                        );
                        if (!string.IsNullOrWhiteSpace(phase.Objective))
                            headerBuilder.AppendLine(
                                $"- **Objetivo de la Fase:** {phase.Objective}"
                            );
                        if (!string.IsNullOrWhiteSpace(phase.PracticalApplication))
                            headerBuilder.AppendLine(
                                $"- **Aplicación Práctica:** {phase.PracticalApplication}"
                            );
                        headerBuilder.Append("---");

                        queries.Add(
                            new NotebookQueryItem(
                                sanitizedOutputName,
                                formattedQuery,
                                headerBuilder.ToString()
                            )
                        );

                        globalStepCounter++;
                    }
                }
            }

            return queries;
        }

        private static string SanitizeFileName(string name)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var cleanName = new string(
                name.Select(ch => invalidChars.Contains(ch) ? '_' : ch).ToArray()
            );

            // Avoid overly long file names in Windows (max 150 chars for base name)
            if (cleanName.Length > 150)
                cleanName = cleanName.Substring(0, 150).TrimEnd();

            return cleanName;
        }
    }
}
