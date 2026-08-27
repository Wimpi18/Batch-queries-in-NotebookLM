using CommandLine;

namespace NotebookLMBatch.Configuration
{
    /// <summary>
    /// Command line arguments and options for the application.
    /// </summary>
    public class CommandLineOptions
    {
        /// <summary>
        /// Gets or sets the execution strategy name to be used.
        /// </summary>
        [Option(
            's',
            "strategy",
            Default = "topics",
            HelpText = "The query strategy to use (e.g. 'topics')."
        )]
        public string Strategy { get; set; } = "topics";

        /// <summary>
        /// Gets or sets the path to the book chapters configuration JSON file.
        /// </summary>
        [Option(
            'c',
            "config",
            Default = "book-chapters.json",
            HelpText = "Path to the book chapters configuration JSON file (only used when strategy is 'book')."
        )]
        public string ConfigPath { get; set; } = "book-chapters.json";

        /// <summary>
        /// Gets or sets the custom subfolder inside 'Outputs' where Markdown files will be saved.
        /// </summary>
        [Option(
            'o',
            "output",
            Default = "",
            HelpText = "Subdirectory inside 'Outputs' to save generated Markdown files (e.g. -o SubfolderName)."
        )]
        public string OutputFolder { get; set; } = string.Empty;
    }
}
