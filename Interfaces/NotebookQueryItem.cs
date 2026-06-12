namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Representa una consulta individual que se enviará a NotebookLM.
    /// </summary>
    /// <param name="Name">Nombre representativo (usado para nombrar el archivo de salida).</param>
    /// <param name="QueryText">El texto completo del prompt a enviar a la libreta.</param>
    public record NotebookQueryItem(string Name, string QueryText);
}
