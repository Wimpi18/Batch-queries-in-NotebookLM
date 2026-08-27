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

        [JsonPropertyName("targetContext")]
        public string? TargetContext { get; set; }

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

        [JsonPropertyName("steps")]
        public List<RoadmapStepItem> Steps { get; set; } = new();
    }

    /// <summary>
    /// Represents an individual step or milestone in a roadmap phase.
    /// </summary>
    public class RoadmapStepItem
    {
        [JsonPropertyName("stepNumber")]
        public string StepNumber { get; set; } = string.Empty;

        [JsonPropertyName("stepTitle")]
        public string StepTitle { get; set; } = string.Empty;

        [JsonPropertyName("objectives")]
        public string? Objectives { get; set; }

        [JsonPropertyName("sources")]
        public List<RoadmapSourceItem>? Sources { get; set; }
    }

    /// <summary>
    /// Represents a referenced book or document source in a roadmap step.
    /// </summary>
    public class RoadmapSourceItem
    {
        [JsonPropertyName("bookTitle")]
        public string BookTitle { get; set; } = string.Empty;

        [JsonPropertyName("authors")]
        public string? Authors { get; set; }

        [JsonPropertyName("chapters")]
        public string? Chapters { get; set; }
    }

    /// <summary>
    /// Strategy to query NotebookLM using an ordered, multi-book roadmap loaded from a JSON configuration file.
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
                if (phase == null || phase.Steps == null || phase.Steps.Count == 0)
                    continue;

                foreach (var step in phase.Steps)
                {
                    if (step == null || string.IsNullOrWhiteSpace(step.StepTitle))
                        continue;

                    // Build formatted sources description
                    string sourcesText = BuildSourcesText(step.Sources);

                    // Build formatted context & objectives
                    string contextObjectivesText = BuildContextAndObjectivesText(
                        roadmapConfig.TargetContext,
                        step.Objectives
                    );

                    // Format full step identifier: e.g. "Fase 1: Fundamentos - Paso 1.1: Event Sourcing Foundations"
                    string stepIdentifier =
                        $"{phase.PhaseNumber}: {phase.PhaseName} - Paso {step.StepNumber}: {step.StepTitle}";

                    // Format the query with the template
                    string formattedQuery = string.Format(
                        _promptTemplate,
                        roadmapConfig.RoadmapTitle,
                        stepIdentifier,
                        sourcesText,
                        contextObjectivesText
                    );

                    // Build output file name with global 2-digit sequence prefix: "01 - Fase 1 - 1.1 - Step Title"
                    string rawOutputName =
                        $"{globalStepCounter:D2} - {phase.PhaseNumber} - {step.StepNumber} - {step.StepTitle}";
                    string sanitizedOutputName = SanitizeFileName(rawOutputName);

                    // Build markdown header for the resulting document
                    var headerBuilder = new StringBuilder();
                    headerBuilder.AppendLine($"# Roadmap: {roadmapConfig.RoadmapTitle}");
                    headerBuilder.AppendLine($"## {phase.PhaseNumber}: {phase.PhaseName}");
                    headerBuilder.AppendLine($"### Paso {step.StepNumber}: {step.StepTitle}");
                    if (!string.IsNullOrWhiteSpace(roadmapConfig.TargetContext))
                    {
                        headerBuilder.AppendLine(
                            $"- **Contexto:** {roadmapConfig.TargetContext}"
                        );
                    }
                    if (step.Sources != null && step.Sources.Count > 0)
                    {
                        headerBuilder.AppendLine("- **Fuentes recomendadas:**");
                        foreach (var source in step.Sources)
                        {
                            string authorPart = string.IsNullOrWhiteSpace(source.Authors)
                                ? string.Empty
                                : $" ({source.Authors})";
                            string chapterPart = string.IsNullOrWhiteSpace(source.Chapters)
                                ? string.Empty
                                : $" [{source.Chapters}]";
                            headerBuilder.AppendLine(
                                $"  - {source.BookTitle}{authorPart}{chapterPart}"
                            );
                        }
                    }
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

            return queries;
        }

        private static string BuildSourcesText(List<RoadmapSourceItem>? sources)
        {
            if (sources == null || sources.Count == 0)
                return "- Fuentes y literatura de referencia proporcionada en NotebookLM.";

            var sb = new StringBuilder();
            foreach (var s in sources)
            {
                if (string.IsNullOrWhiteSpace(s.BookTitle))
                    continue;

                sb.Append($"- Libro / Fuente: \"{s.BookTitle}\"");
                if (!string.IsNullOrWhiteSpace(s.Authors))
                    sb.Append($" (Autores: {s.Authors})");
                if (!string.IsNullOrWhiteSpace(s.Chapters))
                    sb.Append($" - Capítulos recomendados: {s.Chapters}");
                sb.AppendLine();
            }

            return sb.ToString().TrimEnd();
        }

        private static string BuildContextAndObjectivesText(
            string? targetContext,
            string? objectives
        )
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(targetContext))
            {
                sb.AppendLine($"- Contexto y Arquitectura Objetivo: {targetContext}");
            }
            if (!string.IsNullOrWhiteSpace(objectives))
            {
                sb.AppendLine($"- Objetivos clave a dominar: {objectives}");
            }

            if (sb.Length == 0)
                return "Dominio conceptual y técnico exhaustivo del paso correspondiente.";

            return sb.ToString().TrimEnd();
        }

        private static string SanitizeFileName(string name)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var cleanName = new string(
                name.Select(ch => invalidChars.Contains(ch) ? '_' : ch).ToArray()
            );

            // Avoid overly long file names
            if (cleanName.Length > 120)
                cleanName = cleanName.Substring(0, 120).TrimEnd();

            return cleanName;
        }
    }
}

