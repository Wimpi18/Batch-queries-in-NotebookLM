using System;
using System.IO;

namespace NotebookLMBatch.Infrastructure
{
    public static class EnvLoader
    {
        public static void Load(string filePath)
        {
            if (!File.Exists(filePath))
                return;

            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length > 10 * 1024)
            {
                throw new InvalidOperationException(
                    "El archivo .env excede el tamaño máximo permitido por seguridad (10 KB)."
                );
            }

            foreach (var line in File.ReadAllLines(filePath))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                    continue;

                var parts = trimmed.Split('=', 2);
                if (parts.Length != 2)
                    continue;

                var key = parts[0].Trim();
                var value = parts[1].Trim().Trim('"', '\'');

                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
