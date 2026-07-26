using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Services.Files
{
    public class JsonService<T>
    {
        private static readonly JsonSerializerOptions ReadOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static List<T> LoadConfiguration(string path)
        {
            List<T> result;
            try
            {
                LocalFileService.CreateFileIfNotExist(path, "[]");
                result = JsonSerializer.Deserialize<List<T>>(
                    File.ReadAllText(path),
                    ReadOptions
                ) ?? new List<T>();
            }
            catch (Exception)
            {
                result = new List<T>();
            }
            return result;
        }
        public static void SaveConfiguration(string path, List<T> listObj)
        {
            try
            {
                LocalFileService.CreateFileIfNotExist(path, "[]");
                LocalFileService.WriteTextFile(
                    path,
                    JsonSerializer.Serialize(listObj)
                );
            }
            catch (Exception)
            {
            }
        }
        public static List<T> LoadConfigurationFromResource(string resourceFullName)
        {
            List<T> result;
            using (Stream? manifestResourceStream = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name.Contains("POCO"))?.GetManifestResourceStream("POCO.Resources." + resourceFullName))
            {
                if (manifestResourceStream == null)
                {
                    return new List<T>();
                }

                result = JsonSerializer.Deserialize<List<T>>(
                    new StreamReader(manifestResourceStream).ReadToEnd(),
                    ReadOptions
                ) ?? new List<T>();
            }
            return result;
        }
        public static void SaveJsonToFile(string path, T obj, bool camelCaseConverted = false)
        {
            try
            {
                string? directoryName = Path.GetDirectoryName(path);
                bool flag = !Directory.Exists(directoryName);
                if (flag)
                {
                    Directory.CreateDirectory(directoryName!);
                }
                JsonSerializerOptions options = new()
                {
                    PropertyNamingPolicy = camelCaseConverted
                        ? JsonNamingPolicy.CamelCase
                        : null,
                    WriteIndented = camelCaseConverted
                };

                File.WriteAllText(
                    path,
                    JsonSerializer.Serialize(obj, options)
                );
            }
            catch
            {
                throw;
            }
        }
        public static T? LoadSingleConfiguration(string path)
        {
            T? result;
            try
            {
                result = JsonSerializer.Deserialize<T>(
                    File.ReadAllText(path),
                    ReadOptions
                );
            }
            catch (Exception)
            {
                result = default;
            }
            return result;
        }
        public static T TextToJsonObject(string rawText)
        {
            return JsonSerializer.Deserialize<T>(
                rawText,
                ReadOptions
            ) ?? throw new JsonException("JSON không thể chuyển thành đối tượng hợp lệ");
        }
    }
}
