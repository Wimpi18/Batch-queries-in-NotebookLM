using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Default query strategy that uses a static list of topics
    /// and formats them with a common base prompt template.
    /// </summary>
    public class DefaultTopicsQueryStrategy : IQueryProviderStrategy
    {
        private readonly string[] _topics;
        private readonly string _basePrompt;

        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultTopicsQueryStrategy"/> class.
        /// </summary>
        /// <param name="topics">The list of topics to process.</param>
        /// <param name="basePrompt">The base prompt template containing the placeholder {0}.</param>
        public DefaultTopicsQueryStrategy(string[] topics, string basePrompt)
        {
            _topics = topics ?? throw new ArgumentNullException(nameof(topics));
            _basePrompt = basePrompt ?? throw new ArgumentNullException(nameof(basePrompt));
        }

        /// <inheritdoc />
        public Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(
            CancellationToken cancellationToken = default
        )
        {
            var queries = new List<NotebookQueryItem>();
            foreach (var topic in _topics)
            {
                if (string.IsNullOrWhiteSpace(topic))
                    continue;

                // Replace the {0} placeholder with the current topic name
                string formattedQuery = _basePrompt.Replace("{0}", topic);
                queries.Add(new NotebookQueryItem(topic, formattedQuery));
            }

            return Task.FromResult<IEnumerable<NotebookQueryItem>>(queries);
        }
    }
}
