using System.Reflection;
using System.Text;

namespace PhoneFarm.Core.Services.Files
{
    public static class EmbeddedResourceService
    {
        public static string ReadText(string fileName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            string[] names = assembly.GetManifestResourceNames();

            string? resourceName = names.FirstOrDefault(x =>
                x.EndsWith(fileName, StringComparison.OrdinalIgnoreCase)
            );

            if (string.IsNullOrEmpty(resourceName))
            {
                throw new FileNotFoundException(
                    $"Không tìm thấy embedded resource: {fileName}. Available: {string.Join(", ", names)}"
                );
            }

            using Stream? stream = assembly.GetManifestResourceStream(resourceName);

            if (stream == null)
            {
                throw new FileNotFoundException($"Không mở được embedded resource: {resourceName}");
            }

            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}