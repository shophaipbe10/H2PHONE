
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Services.Android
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
                result = null!;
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
                        if (!(plainText != null && plainText.Length > 0))
            {
                throw new ArgumentNullException("plainText");
            }
                        if (Key != null && Key.Length != 0)
            {
                                if (IV != null && IV.Length != 0)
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
            bool hasCipherText = cipherText != null && cipherText.Length != 0;
            string result;
            if (hasCipherText)
            {
                                if (Key != null && Key.Length != 0)
                {
                                        if (IV != null && IV.Length != 0)
                    {
                        using (Aes aes = Aes.Create())
                        {
                            aes.Key = Key;
                            aes.IV = IV;
                            ICryptoTransform transform = aes.CreateDecryptor(aes.Key, aes.IV);
                            using (MemoryStream memoryStream = new MemoryStream(cipherText!))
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
                    result = null!;
                }
                else
                {
                    result = null!;
                }
            }
            else
            {
                result = null!;
            }
            return result;
        }

        private static byte[] GetBytes(string input, int length)
        {
            byte[] repeatedBytes = new byte[length];
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            int sourceIndex = 0;
            for (int i = 0; i < length; i++)
            {
                repeatedBytes[i] = bytes[sourceIndex];
                sourceIndex++;
                                if (sourceIndex >= bytes.Length)
                {
                    sourceIndex = 0;
                }
            }
            return repeatedBytes;
        }

        private static string KEY = "project.cpidng_2021";

        private static string IV = "miChanger_New";
    }
}
