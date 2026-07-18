using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.Security
{
    public class AESService
    {
        public static string Encrypt(string plainText)
        {
            string result;
            try
            {
                result = Convert.ToBase64String(AESService.EncryptStringToBytes_Aes(plainText, AESService.GetBytes(AESService.KEY, 32), AESService.GetBytes(AESService.IV, 16)));
            }
            catch
            {
                result = null;
            }
            return result;
        }

        public static string Decrypt(string encryptedText)
        {
            string result;
            try
            {
                result = AESService.DecryptStringFromBytes_Aes(Convert.FromBase64String(encryptedText), AESService.GetBytes(AESService.KEY, 32), AESService.GetBytes(AESService.IV, 16));
            }
            catch
            {
                result = encryptedText;
            }
            return result;
        }

        public static byte[] EncryptStringToBytes_Aes(string plainText, byte[] Key, byte[] IV)
        {
            bool flag = plainText != null && plainText.Length > 0;
            if (!flag)
            {
                throw new ArgumentNullException("plainText");
            }
            bool flag2 = Key != null && Key.Length != 0;
            if (flag2)
            {
                bool flag3 = IV != null && IV.Length != 0;
                if (flag3)
                {
                    using (Aes aes = Aes.Create())
                    {
                        aes.Key = Key;
                        aes.IV = IV;
                        ICryptoTransform transform = aes.CreateEncryptor(aes.Key, aes.IV);
                        using (MemoryStream memoryStream = new MemoryStream())
                        {
                            using (CryptoStream cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write))
                            {
                                using (StreamWriter streamWriter = new StreamWriter(cryptoStream))
                                {
                                    streamWriter.Write(plainText);
                                }
                                return memoryStream.ToArray();
                            }
                        }
                    }
                }
                throw new ArgumentNullException("IV");
            }
            throw new ArgumentNullException("Key");
        }

        private static string DecryptStringFromBytes_Aes(byte[] cipherText, byte[] Key, byte[] IV)
        {
            bool flag = cipherText != null && cipherText.Length != 0;
            string result;
            if (flag)
            {
                bool flag2 = Key != null && Key.Length != 0;
                if (flag2)
                {
                    bool flag3 = IV != null && IV.Length != 0;
                    if (flag3)
                    {
                        using (Aes aes = Aes.Create())
                        {
                            aes.Key = Key;
                            aes.IV = IV;
                            ICryptoTransform transform = aes.CreateDecryptor(aes.Key, aes.IV);
                            using (MemoryStream memoryStream = new MemoryStream(cipherText))
                            {
                                using (CryptoStream cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Read))
                                {
                                    using (StreamReader streamReader = new StreamReader(cryptoStream))
                                    {
                                        return streamReader.ReadToEnd();
                                    }
                                }
                            }
                        }
                    }
                    result = null;
                }
                else
                {
                    result = null;
                }
            }
            else
            {
                result = null;
            }
            return result;
        }

        private static byte[] GetBytes(string input, int length)
        {
            byte[] array = new byte[length];
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            int num = 0;
            for (int i = 0; i < length; i++)
            {
                array[i] = bytes[num];
                num++;
                bool flag = num >= bytes.Length;
                if (flag)
                {
                    num = 0;
                }
            }
            return array;
        }

        private static string KEY = "project.cpidng_2021";

        private static string IV = "miChanger_New";
    }
}
