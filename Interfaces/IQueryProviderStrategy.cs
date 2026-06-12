using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Defines the strategy contract to obtain queries for batch processing.
    /// </summary>
    public interface IQueryProviderStrategy
    {
        /// <summary>
        /// Asynchronously retrieves the list of queries to be processed.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A collection of query items.</returns>
        Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(
            CancellationToken cancellationToken = default
        );
    }
}
