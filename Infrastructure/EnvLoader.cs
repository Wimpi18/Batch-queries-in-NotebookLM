using System;
using System.IO;

namespace NotebookLMBatch.Infrastructure
{
    /// <summary>
    /// Utility class to load environment variables from a local .env file.
    /// </summary>
    public static class EnvLoader
    {
        /// <summary>
        /// Loads environment variables from the specified file.
        /// </summary>
        /// <param name="filePath">The path to the .env file.</param>
        public static void Load(string filePath)
        {
            if (!File.Exists(filePath))
                return;

            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length > 10 * 1024)
            {
                throw new InvalidOperationException(
                    "The .env file exceeds the maximum allowed size for security reasons (10 KB)."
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
