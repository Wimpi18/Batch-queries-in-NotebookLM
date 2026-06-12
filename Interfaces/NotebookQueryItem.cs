namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Represents an individual query to be sent to NotebookLM.
    /// </summary>
    /// <param name="Name">Representative name (used to name the output file).</param>
    /// <param name="QueryText">The complete prompt text to send to the notebook.</param>
    public record NotebookQueryItem(string Name, string QueryText);
}
