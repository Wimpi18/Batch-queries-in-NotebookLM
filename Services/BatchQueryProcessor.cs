using System;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    public class BatchQueryProcessor
    {
        private readonly INotebookLmClient _client;
        private readonly IResultWriter _writer;
        private readonly IQueryProviderStrategy _strategy;

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="BatchQueryProcessor"/>.
        /// </summary>
        /// <param name="client">Cliente de la API de NotebookLM.</param>
        /// <param name="writer">Escritor de resultados de consulta.</param>
        /// <param name="strategy">Estrategia proveedora de las consultas.</param>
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
        /// Procesa por lotes las consultas obtenidas mediante la estrategia para el ID de libreta provisto.
        /// </summary>
        /// <param name="notebookId">ID de la libreta de NotebookLM.</param>
        /// <param name="cancellationToken">Token de cancelación.</param>
        public async Task ProcessBatchAsync(
            string notebookId,
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrEmpty(notebookId))
                throw new ArgumentException(
                    "El ID de libreta no puede estar vacío.",
                    nameof(notebookId)
                );

            Console.WriteLine(
                $"--- Iniciando procesamiento en lote para la libreta: {notebookId} ---"
            );
            Console.WriteLine();

            var queries = await _strategy.GetQueriesAsync(cancellationToken);

            foreach (var queryItem in queries)
            {
                if (queryItem == null || string.IsNullOrWhiteSpace(queryItem.Name))
                    continue;

                Console.WriteLine($"Procesando tema/consulta: '{queryItem.Name}'...");

                // Llamar al cliente de NotebookLM con el query de la estrategia
                var queryResponse = await _client.QueryNotebookAsync(
                    notebookId,
                    queryItem.QueryText,
                    cancellationToken: cancellationToken
                );

                // Escribir el resultado usando el escritor abstraído
                await _writer.WriteResultAsync(queryItem.Name, queryResponse);
                Console.WriteLine();
            }

            Console.WriteLine(
                "--- Procesamiento en lote completado. Todas las consultas fueron procesadas. ---"
            );
        }
    }
}
