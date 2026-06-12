using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Defines the client contract to interact with NotebookLM.
    /// </summary>
    public interface INotebookLmClient
    {
        /// <summary>
        /// Initializes the connection to the NotebookLM MCP server.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task InitializeAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Queries a NotebookLM notebook.
        /// </summary>
        /// <param name="notebookId">The target notebook UUID.</param>
        /// <param name="query">The prompt text to send.</param>
        /// <param name="sourceIds">Optional list of specific source UUIDs to query.</param>
        /// <param name="conversationId">Optional conversation ID to maintain chat context.</param>
        /// <param name="timeout">Optional custom request timeout in seconds.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The synthesized answer from NotebookLM.</returns>
        Task<string> QueryNotebookAsync(
            string notebookId,
            string query,
            List<string>? sourceIds = null,
            string? conversationId = null,
            double? timeout = null,
            CancellationToken cancellationToken = default
        );

        /// <summary>
        /// Reloads authentication tokens from disk or cache in the MCP server session.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The status or message response from the MCP server.</returns>
        Task<string> RefreshAuthAsync(CancellationToken cancellationToken = default);
    }
}
