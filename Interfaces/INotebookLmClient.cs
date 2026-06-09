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
    }
}
