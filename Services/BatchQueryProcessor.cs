using System;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Processes queries in batches using a specified query strategy.
    /// </summary>
    public class BatchQueryProcessor
    {
        private readonly INotebookLmClient _client;
        private readonly IResultWriter _writer;
        private readonly IQueryProviderStrategy _strategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="BatchQueryProcessor"/> class.
        /// </summary>
        /// <param name="client">The NotebookLM API client.</param>
        /// <param name="writer">The writer for query results.</param>
        /// <param name="strategy">The query provider strategy.</param>
        public BatchQueryProcessor(
            INotebookLmClient client,
            IResultWriter writer,
            IQueryProviderStrategy strategy
        )
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        /// <summary>
        /// Processes the batch of queries obtained from the strategy for the specified notebook.
        /// </summary>
        /// <param name="notebookId">The target NotebookLM notebook UUID.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        public async Task ProcessBatchAsync(
            string notebookId,
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrEmpty(notebookId))
                throw new ArgumentException("Notebook ID cannot be empty.", nameof(notebookId));

            Console.WriteLine($"--- Starting batch processing for notebook: {notebookId} ---");
            Console.WriteLine();

            var queries = await _strategy.GetQueriesAsync(cancellationToken);

            foreach (var queryItem in queries)
            {
                if (queryItem == null || string.IsNullOrWhiteSpace(queryItem.Name))
                    continue;

                Console.WriteLine($"Processing topic/query: '{queryItem.Name}'...");

                // Call the NotebookLM client using the prompt from the strategy
                var queryResponse = await _client.QueryNotebookAsync(
                    notebookId,
                    queryItem.QueryText,
                    cancellationToken: cancellationToken
                );

                // Prepend header if present in the query item
                string finalContent = string.IsNullOrEmpty(queryItem.Header)
                    ? queryResponse
                    : queryItem.Header + Environment.NewLine + Environment.NewLine + queryResponse;

                // Write the query response using the result writer
                await _writer.WriteResultAsync(queryItem.Name, finalContent);
                Console.WriteLine();
            }

            Console.WriteLine(
                "--- Batch processing completed. All queries have been processed. ---"
            );
        }
    }
}
