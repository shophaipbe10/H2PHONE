using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.Files
{
    public class JsonService<T>
    {
        // Token: 0x060002D7 RID: 727 RVA: 0x00017ACC File Offset: 0x00015CCC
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

        // Token: 0x060002D8 RID: 728 RVA: 0x00017B0C File Offset: 0x00015D0C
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

        // Token: 0x060002D9 RID: 729 RVA: 0x00017B50 File Offset: 0x00015D50
        public static List<T> LoadConfigurationFromResource(string resourceFullName)
        {
            List<T> result;
            using (Stream manifestResourceStream = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name.Contains("POCO")).GetManifestResourceStream("POCO.Resources." + resourceFullName))
            {
                result = JsonConvert.DeserializeObject<List<T>>(new StreamReader(manifestResourceStream).ReadToEnd());
            }
            return result;
        }

        // Token: 0x060002DA RID: 730 RVA: 0x00017BD0 File Offset: 0x00015DD0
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

        // Token: 0x060002DB RID: 731 RVA: 0x00017C90 File Offset: 0x00015E90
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

        // Token: 0x060002DC RID: 732 RVA: 0x00017CCC File Offset: 0x00015ECC
        public static T TextToJsonObject(string rawText)
        {
            return JsonConvert.DeserializeObject<T>(rawText);
        }
    }
}
