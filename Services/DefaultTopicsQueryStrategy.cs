using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Estrategia de consulta por defecto que utiliza una lista estática de temas
    /// y les aplica un prompt base común.
    /// </summary>
    public class DefaultTopicsQueryStrategy : IQueryProviderStrategy
    {
        private readonly string[] _topics;
        private readonly string _basePrompt;

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="DefaultTopicsQueryStrategy"/>.
        /// </summary>
        /// <param name="topics">Lista de temas a procesar.</param>
        /// <param name="basePrompt">Prompt base con marcador de posición {0}.</param>
        public DefaultTopicsQueryStrategy(string[] topics, string basePrompt)
        {
            _topics = topics ?? throw new ArgumentNullException(nameof(topics));
            _basePrompt = basePrompt ?? throw new ArgumentNullException(nameof(basePrompt));
        }

        /// <inheritdoc />
        public Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(CancellationToken cancellationToken = default)
        {
            var queries = new List<NotebookQueryItem>();
            foreach (var topic in _topics)
            {
                if (string.IsNullOrWhiteSpace(topic))
                    continue;

                // Reemplazar marcador {0} con el tema actual
                string formattedQuery = _basePrompt.Replace("{0}", topic);
                queries.Add(new NotebookQueryItem(topic, formattedQuery));
            }

            return Task.FromResult<IEnumerable<NotebookQueryItem>>(queries);
        }
    }
}
