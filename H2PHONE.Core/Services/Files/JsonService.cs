using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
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
        public static List<T> LoadConfiguration(string path)
        {
            List<T> result;
            try
            {
                LocalFileService.CreateFileIfNotExist(path, "[]");
                result = JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(path));
            }
            catch (Exception)
            {
                result = null;
            }
            return result;
        }
        public static void SaveConfiguration(string path, List<T> listObj)
        {
            try
            {
                LocalFileService.CreateFileIfNotExist(path, "[]");
                LocalFileService.WriteTextFile(path, JsonConvert.SerializeObject(listObj, Formatting.None));
            }
            catch (Exception)
            {
            }
        }
        public static List<T> LoadConfigurationFromResource(string resourceFullName)
        {
            List<T> result;
            using (Stream manifestResourceStream = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name.Contains("POCO")).GetManifestResourceStream("POCO.Resources." + resourceFullName))
            {
                result = JsonConvert.DeserializeObject<List<T>>(new StreamReader(manifestResourceStream).ReadToEnd());
            }
            return result;
        }
        public static void SaveJsonToFile(string path, T obj, bool camelCaseConverted = false)
        {
            try
            {
                string directoryName = Path.GetDirectoryName(path);
                bool flag = !Directory.Exists(directoryName);
                if (flag)
                {
                    Directory.CreateDirectory(directoryName);
                }
                using (StreamWriter streamWriter = File.CreateText(path))
                {
                    bool flag2 = !camelCaseConverted;
                    if (flag2)
                    {
                        new JsonSerializer().Serialize(streamWriter, obj);
                    }
                    else
                    {
                        DefaultContractResolver contractResolver = new DefaultContractResolver
                        {
                            NamingStrategy = new CamelCaseNamingStrategy()
                        };
                        streamWriter.Write(JsonConvert.SerializeObject(obj, new JsonSerializerSettings
                        {
                            ContractResolver = contractResolver,
                            Formatting = Formatting.Indented
                        }));
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        public static T LoadSingleConfiguration(string path)
        {
            T result;
            try
            {
                result = JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
            }
            catch (Exception)
            {
                result = default(T);
            }
            return result;
        }
        public static T TextToJsonObject(string rawText)
        {
            return JsonConvert.DeserializeObject<T>(rawText);
        }
    }
}
