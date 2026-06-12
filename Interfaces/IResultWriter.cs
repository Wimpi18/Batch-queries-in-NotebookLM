using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Defines the contract for writing query results.
    /// </summary>
    public interface IResultWriter
    {
        /// <summary>
        /// Writes the query result content for a specific topic.
        /// </summary>
        /// <param name="topicName">The name of the topic.</param>
        /// <param name="content">The response content to save.</param>
        Task WriteResultAsync(string topicName, string content);
    }
}
