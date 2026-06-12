using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Represents the structure of the book chapter configuration.
    /// </summary>
    public class BookConfig
    {
        /// <summary>
        /// Gets or sets the title of the book.
        /// </summary>
        [JsonPropertyName("bookTitle")]
        public string BookTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the list of chapters in the book.
        /// </summary>
        [JsonPropertyName("chapters")]
        public List<ChapterItem> Chapters { get; set; } = new();
    }

    /// <summary>
    /// Represents an individual chapter item in the configuration.
    /// </summary>
    public class ChapterItem
    {
        /// <summary>
        /// Gets or sets the chapter number (e.g., 7.1).
        /// </summary>
        [JsonPropertyName("chapterNumber")]
        public string ChapterNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the chapter name.
        /// </summary>
        [JsonPropertyName("chapterName")]
        public string ChapterName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Strategy to query NotebookLM using book title and chapter definitions loaded from a JSON configuration file.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="BookChaptersQueryStrategy"/> class.
    /// </remarks>
    /// <param name="configPath">Path to the JSON configuration file.</param>
    /// <param name="promptTemplate">The prompt template to use.</param>
    public class BookChaptersQueryStrategy(string configPath, string promptTemplate)
        : IQueryProviderStrategy
    {
        private readonly string _configPath =
            configPath ?? throw new ArgumentNullException(nameof(configPath));
        private readonly string _promptTemplate =
            promptTemplate ?? throw new ArgumentNullException(nameof(promptTemplate));

        /// <inheritdoc />
        public async Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrWhiteSpace(_configPath))
            {
                throw new ArgumentException(
                    "Configuration path cannot be null or whitespace.",
                    nameof(_configPath)
                );
            }

            // Path Traversal Mitigation: Ensure the path is resolved and validated
            string absolutePath = Path.GetFullPath(_configPath);
            if (!File.Exists(absolutePath))
            {
                throw new FileNotFoundException(
                    $"Configuration file not found at: '{absolutePath}'",
                    _configPath
                );
            }

            // Read the JSON file content asynchronously
            string jsonContent = await File.ReadAllTextAsync(absolutePath, cancellationToken)
                .ConfigureAwait(false);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            BookConfig? bookConfig = JsonSerializer.Deserialize<BookConfig>(jsonContent, options);
            if (bookConfig == null || string.IsNullOrWhiteSpace(bookConfig.BookTitle))
            {
                throw new InvalidOperationException(
                    "Invalid configuration: BookTitle must not be empty."
                );
            }

            if (bookConfig.Chapters == null || bookConfig.Chapters.Count == 0)
            {
                throw new InvalidOperationException(
                    "Invalid configuration: The chapters list is empty or missing."
                );
            }

            var queries = new List<NotebookQueryItem>();
            foreach (var chapter in bookConfig.Chapters)
            {
                if (
                    string.IsNullOrWhiteSpace(chapter.ChapterNumber)
                    || string.IsNullOrWhiteSpace(chapter.ChapterName)
                )
                {
                    continue;
                }

                // Format the query with the chapter name and book title
                string formattedQuery = string.Format(
                    _promptTemplate,
                    chapter.ChapterName,
                    bookConfig.BookTitle
                );

                // Build output filename prefix/name: "7.1 - Chapter Name"
                string outputName = $"{chapter.ChapterNumber} - {chapter.ChapterName}";

                // Build the header to prepend to the result file content
                string header =
                    $"# Book: {bookConfig.BookTitle}{Environment.NewLine}"
                    + $"## Chapter: {chapter.ChapterNumber} - {chapter.ChapterName}{Environment.NewLine}"
                    + $"---";

                queries.Add(new NotebookQueryItem(outputName, formattedQuery, header));
            }

            return queries;
        }
    }
}
