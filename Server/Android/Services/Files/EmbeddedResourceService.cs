using System.Reflection;
using System.Text;
using System.Text.Json;

namespace H2.Server.Android.Services.Files
{
    public static class EmbeddedResourceService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static string ReadAllText(string fileName)
        {
            using Stream stream = OpenStream(fileName);
            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        public static IEnumerable<string> ReadLines(string fileName)
        {
            using Stream stream = OpenStream(fileName);
            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);

            while (reader.ReadLine() is string line)
            {
                yield return line;
            }
        }

        public static T ReadJson<T>(string fileName)
            where T : class
        {
            string json = ReadAllText(fileName);

            return JsonSerializer.Deserialize<T>(json, JsonOptions)
                ?? throw new InvalidDataException(
                    $"Không thể đọc embedded JSON resource: {fileName}."
                );
        }

        private static Stream OpenStream(string fileName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string[] names = assembly.GetManifestResourceNames();
            string normalizedFileName = fileName
                .Replace('/', '.')
                .Replace('\\', '.');
            string? resourceName = names.FirstOrDefault(x =>
                x.EndsWith(normalizedFileName, StringComparison.OrdinalIgnoreCase)
            );

            if (string.IsNullOrEmpty(resourceName))
            {
                throw new FileNotFoundException(
                    $"Không tìm thấy embedded resource: {fileName}. Available: {string.Join(", ", names)}"
                );
            }

            return assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"Không mở được embedded resource: {resourceName}");
        }
    }
}
