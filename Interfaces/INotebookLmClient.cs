using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    public interface INotebookLmClient
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);

        Task<string> QueryNotebookAsync(
            string notebookId,
            string query,
            List<string>? sourceIds = null,
            string? conversationId = null,
            double? timeout = null,
            CancellationToken cancellationToken = default
        );

        /// <summary>
        /// Recarga los tokens de autenticación desde el disco o memoria caché en el servidor MCP.
        /// </summary>
        /// <param name="cancellationToken">Token de cancelación.</param>
        /// <returns>La respuesta del servidor en formato de texto.</returns>
        Task<string> RefreshAuthAsync(CancellationToken cancellationToken = default);
    }
}
