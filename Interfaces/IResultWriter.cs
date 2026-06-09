using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    public interface IResultWriter
    {
        Task WriteResultAsync(string topicName, string content);
    }
}
