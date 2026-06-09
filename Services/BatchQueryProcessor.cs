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

        public BatchQueryProcessor(INotebookLmClient client, IResultWriter writer)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        }

        public async Task ProcessBatchAsync(
            string notebookId,
            string[] topics,
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrEmpty(notebookId))
                throw new ArgumentException(
                    "El ID de libreta no puede estar vacío.",
                    nameof(notebookId)
                );
            if (topics == null || topics.Length == 0)
                throw new ArgumentException(
                    "La lista de temas no puede estar vacía o nula.",
                    nameof(topics)
                );

            Console.WriteLine(
                $"--- Iniciando procesamiento en lote para la libreta: {notebookId} ---"
            );
            Console.WriteLine();

            foreach (var topic in topics)
            {
                if (string.IsNullOrWhiteSpace(topic))
                    continue;

                Console.WriteLine($"Procesando tema: '{topic}'...");

                // Formatear el prompt genérico con el tema actual
                string query = PromptConfig.BasePrompt.Replace("{0}", topic);

                // Llamar al cliente abstraído
                var queryResponse = await _client.QueryNotebookAsync(
                    notebookId,
                    query,
                    cancellationToken: cancellationToken
                );

                // Escribir el resultado usando el escritor abstraído
                await _writer.WriteResultAsync(topic, queryResponse);
                Console.WriteLine();
            }

            Console.WriteLine(
                "--- Procesamiento en lote completado. Todos los temas fueron procesados. ---"
            );
        }
    }
}
