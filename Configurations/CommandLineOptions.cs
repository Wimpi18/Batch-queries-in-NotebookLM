using CommandLine;

namespace NotebookLMBatch.Configuration
{
    /// <summary>
    /// Opciones y argumentos de línea de comandos para la aplicación.
    /// </summary>
    public class CommandLineOptions
    {
        /// <summary>
        /// Obtiene o establece el nombre de la estrategia de ejecución a utilizar.
        /// </summary>
        [Option(
            's',
            "strategy",
            Default = "topics",
            HelpText = "La estrategia de consultas a usar (ej: 'topics')."
        )]
        public string Strategy { get; set; } = "topics";
    }
}
