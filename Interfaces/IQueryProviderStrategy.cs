using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NotebookLMBatch.Interfaces
{
    /// <summary>
    /// Define la estrategia para obtener las consultas que serán procesadas por lotes.
    /// </summary>
    public interface IQueryProviderStrategy
    {
        /// <summary>
        /// Obtiene de forma asíncrona la lista de consultas a procesar.
        /// </summary>
        /// <param name="cancellationToken">Token de cancelación.</param>
        /// <returns>Una colección de elementos de consulta.</returns>
        Task<IEnumerable<NotebookQueryItem>> GetQueriesAsync(CancellationToken cancellationToken = default);
    }
}
