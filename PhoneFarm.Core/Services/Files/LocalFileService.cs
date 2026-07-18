using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.Files
{
    public class LocalFileService
    {
        public static void CreateFileIfNotExist(string path, string writer = "")
        {
            try
            {
                bool flag = File.Exists(path);
                if (!flag)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (FileStream fileStream = File.Create(path))
                    {
                        bool canWrite = fileStream.CanWrite;
                        if (canWrite)
                        {
                            using (StreamWriter streamWriter = new StreamWriter(fileStream))
                            {
                                streamWriter.Write(writer);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        public static void WriteTextFile(string path, string content)
        {
            LocalFileService.CreateFileIfNotExist(path, "");
            using (TextWriter textWriter = new StreamWriter(new FileInfo(path).Open(FileMode.Truncate)))
            {
                textWriter.Write(content);
            }
        }
    }
}
