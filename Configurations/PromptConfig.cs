namespace NotebookLMBatch
{
    public static class PromptConfig
    {
        /// <summary>
        /// Common core instructions used by all query prompts.
        /// </summary>
        private const string CommonInstructions =
            @"
            DIRECTRIZ OBLIGATORIA DE ENTREGA Y FORMATO (SIN ARTEFACTOS EN STUDIO):
            - No crees, no guardes ni generes ningún artefacto, nota, guía o documento en el panel de Studio de NotebookLM.
            - No delegues el contenido a Studio ni respondas con un mensaje indicando que el material fue guardado en Studio.
            - Escribe TODO el contenido completo, exhaustivo y detallado en formato Markdown directamente en el cuerpo de esta respuesta de chat.

            Para este ejercicio, asume que es mi primera vez interactuando con este tema. No omitas ningún detalle técnico, comando, línea de código relevante o concepto arquitectónico. Prefiero una respuesta larga y minuciosa antes que un resumen.

            Estructura tu respuesta siguiendo estrictamente estos pasos:
            ";

        /// <summary>
        /// Shared body sections for beginner, intermediate, advanced, clarity, and the golden rule.
        /// </summary>
        private const string CommonBodySections =
            @"
            1. CONCEPTOS FUNDAMENTALES (Nivel Principiante)
            - Define el tema desde cero. ¿Qué es, para qué sirve y qué problema resuelve?
            - Desglosa la terminología clave o acrónimos introducidos en la lectura.
            - Explica la lógica básica antes de pasar a la implementación.

            2. CONSTRUCCIÓN DE CONOCIMIENTO (Nivel Intermedio)
            - Explica el flujo de trabajo paso a paso, de manera secuencial y lógica.
            - Si el material incluye configuraciones, código, comandos o diagramas, muéstralos y explica qué hace cada parte.
            - Conecta lo básico que aprendí en el punto anterior con cómo se aplica en un escenario real.

            3. MAESTRÍA TÉCNICA (Nivel Avanzado)
            - Introduce los conceptos complejos, optimizaciones, patrones de diseño o casos de esquina (edge cases) que menciona el texto.
            - Explica el ""por qué"" detrás de estas prácticas avanzadas, no solo el ""cómo"".

            4. SECCIÓN DE CLARIDAD: ""ZONAS DE PELIGRO"" (Análisis de Complejidad)
            Identifica de forma proactiva las partes más confusas, densas o contraintuitivas del material (aquellas que suelen hacer que un estudiante se rinda). Vuelve a explicarlas utilizando:
            - Lenguaje sumamente sencillo y directo.
            - Analogías del mundo real que conecten lo abstracto con lo tangible.
            - Ejemplos prácticos de ""antes y después"" o ""boceto mental"".

            5. SÍNTESIS CONTEXTUAL Y COMPLEMENTO MULTIFUENTE
            - Integra los datos de este tema con el resto de las fuentes cargadas.
            - No te limites a repetir; conecta los conceptos indicando explícitamente el origen de la información (ej. ""Según el Documento X..."", ""En contraste con el Libro Y..."").
            - Si hay contradicciones o enfoques diferentes entre las fuentes sobre este tema, detállalas claramente.

            6. TALLER PRÁCTICO EVALUATIVO (Sin Omisiones)
            - Extrae y presenta todos los ejercicios prácticos, preguntas de repaso o desafíos de código que proponga directamente el libro o las fuentes para este tema.
            - Si las fuentes no incluyen ejercicios explícitos, diseña un set de al menos 3 ejercicios prácticos basados estrictamente en el material.

            Regla de oro:
            - Cero artefactos en Studio: Todo debe redactarse directamente aquí en el cuerpo del mensaje, sin generar notas o artefactos en Studio.
            - No resumas para abreviar. Si el libro o la fuente de NotebookLM profundiza en un subtema, tú también debes hacerlo. Mantén el rigor técnico pero hazlo accesible.
            ";

        /// <summary>
        /// Base prompt template for standard topic processing.
        /// Placeholder {0}: Topic Name.
        /// </summary>
        public static readonly string BasePrompt =
            @"Tu objetivo es transformar el tema ""{0}"" en una clase guiada, exhaustiva y ultra-detallada, basada estrictamente en los documentos proporcionados."
            + "\n"
            + CommonInstructions
            + "\n"
            + CommonBodySections;

        /// <summary>
        /// A template to query NotebookLM specifically about a book chapter, using its title and book name.
        /// Placeholder {0}: Chapter Name.
        /// Placeholder {1}: Book Title.
        /// </summary>
        public static readonly string BookChapterPromptTemplate =
            @"Tu objetivo es transformar el capítulo ""{0}"" del libro ""{1}"" en una clase guiada, exhaustiva y ultra-detallada, basada estrictamente en los documentos proporcionados."
            + "\n"
            + CommonInstructions
            + "\n"
            + CommonBodySections;

        /// <summary>
        /// A template to query NotebookLM for a structured learning roadmap chapter query.
        /// Placeholder {0}: Chapter Name / Identifier (e.g. "Chapter 1: Overview of the Journey").
        /// Placeholder {1}: Book Title and Authors.
        /// Placeholder {2}: Phase Identifier and Name.
        /// Placeholder {3}: Phase Details (Description, Objective, Practical Application).
        /// Placeholder {4}: Roadmap Overall Topic.
        /// </summary>
        public static readonly string RoadmapPromptTemplate =
            @"Estás guiando el Roadmap de Aprendizaje sobre ""{4}"".
Tu objetivo es transformar el capítulo ""{0}"" del libro ""{1}"" en una clase guiada, exhaustiva y ultra-detallada, basada estrictamente en los documentos proporcionados.

Ubicación y Contexto en el Roadmap:
- Fase: {2}
{3}"
            + "\n"
            + CommonInstructions
            + "\n"
            + CommonBodySections;
    }
}
