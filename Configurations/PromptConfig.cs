namespace NotebookLMBatch
{
    public static class PromptConfig
    {
        public const string BasePrompt =
            @"
Tu objetivo es transformar el tema ""{0}"" en una clase guiada, exhaustiva y ultra-detallada, basada estrictamente en los documentos proporcionados.

Para este ejercicio, asume que es mi primera vez interactuando con este tema. No omitas ningún detalle técnico, comando, línea de código relevante o concepto arquitectónico. Prefiero una respuesta larga y minuciosa antes que un resumen ejecutivo.

Estructura tu respuesta siguiendo estrictamente estos pasos:

1. TÍTULO EN ESPAÑOL
Coloca el título del tema en español al principio de la respuesta.

2. CONCEPTOS FUNDAMENTALES (Nivel Principiante)
- Define el tema desde cero. ¿Qué es, para qué sirve y qué problema resuelve?
- Desglosa la terminología clave o acrónimos introducidos en la lectura.
- Explica la lógica básica antes de pasar a la implementación.

3. CONSTRUCCIÓN DE CONOCIMIENTO (Nivel Intermedio)
- Explica el flujo de trabajo paso a paso, de manera secuencial y lógica.
- Si el material incluye configuraciones, código, comandos o diagramas, muéstralos y explica qué hace cada parte.
- Conecta lo básico que aprendí en el punto anterior con cómo se aplica en un escenario real.

4. MAESTRÍA TÉCNICA (Nivel Avanzado)
- Introduce los conceptos complejos, optimizaciones, patrones de diseño o casos de esquina (edge cases) que menciona el texto.
- Explica el ""por qué"" detrás de estas prácticas avanzadas, no solo el ""cómo"".

5. SECCIÓN DE CLARIDAD: ""ZONAS DE PELIGRO"" (Análisis de Complejidad)
Identifica de forma proactiva las partes más confusas, densas o contraintuitivas del material (aquellas que suelen hacer que un estudiante se rinda). Vuelve a explicarlas utilizando:
- Lenguaje sumamente sencillo y directo.
- Analogías del mundo real que conecten lo abstracto con lo tangible.
- Ejemplos prácticos de ""antes y después"" o ""boceto mental"".

Regla de oro: No resumas para abreviar. Si el libro o la fuente de NotebookLM profundiza en un subtema, tú también debes hacerlo. Mantén el rigor técnico pero hazlo accesible.
";
    }
}
