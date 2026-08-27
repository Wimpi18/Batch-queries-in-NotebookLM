using System;
using System.Collections.Generic;
using NotebookLMBatch.Configuration;
using NotebookLMBatch.Interfaces;

namespace NotebookLMBatch.Services
{
    /// <summary>
    /// Factory for creating query strategies, supporting dynamic registration to comply with the Open-Closed Principle (OCP).
    /// </summary>
    public class QueryStrategyFactory : IQueryStrategyFactory
    {
        private readonly Dictionary<
            string,
            Func<CommandLineOptions, IQueryProviderStrategy>
        > _registry = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStrategyFactory"/> class and registers default strategies.
        /// </summary>
        public QueryStrategyFactory()
        {
            Register(
                "topics",
                options => new DefaultTopicsQueryStrategy(
                    TopicsConfig.Topics,
                    PromptConfig.BasePrompt
                )
            );

            Register(
                "book",
                options => new BookChaptersQueryStrategy(
                    string.IsNullOrWhiteSpace(options.ConfigPath)
                        ? "book-chapters.json"
                        : options.ConfigPath,
                    PromptConfig.BookChapterPromptTemplate
                )
            );

            Register(
                "roadmap",
                options => new RoadmapQueryStrategy(
                    string.IsNullOrWhiteSpace(options.ConfigPath)
                        ? "roadmap.json"
                        : options.ConfigPath,
                    PromptConfig.RoadmapPromptTemplate
                )
            );
        }

        /// <summary>
        /// Registers a new query strategy factory method.
        /// </summary>
        /// <param name="strategyName">Name of the strategy.</param>
        /// <param name="factoryMethod">The factory function to instantiate the strategy.</param>
        public void Register(
            string strategyName,
            Func<CommandLineOptions, IQueryProviderStrategy> factoryMethod
        )
        {
            if (string.IsNullOrWhiteSpace(strategyName))
                throw new ArgumentException(
                    "Strategy name cannot be null or empty.",
                    nameof(strategyName)
                );

            _registry[strategyName] =
                factoryMethod ?? throw new ArgumentNullException(nameof(factoryMethod));
        }

        /// <inheritdoc />
        public IQueryProviderStrategy Create(CommandLineOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            if (_registry.TryGetValue(options.Strategy, out var factory))
            {
                return factory(options);
            }

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(
                $"Warning: Unknown strategy '{options.Strategy}'. Falling back to 'topics' by default."
            );
            Console.ResetColor();

            return _registry["topics"](options);
        }
    }
}
