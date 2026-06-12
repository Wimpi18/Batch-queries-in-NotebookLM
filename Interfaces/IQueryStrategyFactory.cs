using NotebookLMBatch.Configuration;

namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Factory contract for creating query provider strategies.
    /// </summary>
    public interface IQueryStrategyFactory
    {
        /// <summary>
        /// Creates a query strategy based on the command-line options.
        /// </summary>
        /// <param name="options">The command-line options.</param>
        /// <returns>An implementation of <see cref="IQueryProviderStrategy"/>.</returns>
        IQueryProviderStrategy Create(CommandLineOptions options);
    }
}
