using H2PHONE.Core.Services.RandomInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace H2PHONE.Core.Services.Files
{
    public class XmlService
    {
        public static string getGoogleAccountFromXML(string xmlString)
        {
            XmlDocument xmlDocument = new XmlDocument();
            xmlDocument.LoadXml(xmlString);
            foreach (object obj in xmlDocument.SelectNodes("/accounts/authority"))
            {
                XmlNode xmlNode = (XmlNode)obj;
                XmlAttribute xmlAttribute = xmlNode.Attributes["type"];
                XmlAttribute xmlAttribute2 = xmlNode.Attributes["account"];
                XmlAttribute xmlAttribute3 = xmlNode.Attributes["authority"];
                bool flag = xmlAttribute.Value.Equals("com.google") && xmlAttribute3.Value.Contains("com.google.android.gms") && Regex.IsMatch(xmlAttribute2.Value, "^(?(\")(\".+?(?<!\\\\)\"@)|(([0-9a-z]((\\.(?!\\.))|[-!#\\$%&'\\*\\+/=\\?\\^`\\{\\}\\|~\\w])*)(?<=[0-9a-z])@))(?(\\[)(\\[(\\d{1,3}\\.){3}\\d{1,3}\\])|(([0-9a-z][-0-9a-z]*[0-9a-z]*\\.)+[a-z0-9][\\-a-z0-9]{0,22}[a-z0-9]))$", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250.0));
                if (flag)
                {
                    return xmlAttribute2.Value;
                }
            }
            return string.Empty;
        }
        public static string editPackagesInfo(string xmlPath, string base64StringRandom = "", string userId = "", params string[] packageNameList)
        {
            string text = string.Empty;
            try
            {
                XDocument xdocument = XDocument.Load(xmlPath);
                foreach (string text2 in packageNameList)
                {
                    bool flag = string.IsNullOrEmpty(text2.Replace(" ", ""));
                    if (!flag)
                    {
                        XElement xelement = xdocument.XPathSelectElement("//package[@name='" + text2 + "']");
                        bool flag2 = xelement == null;
                        if (!flag2)
                        {
                            string value = xelement.Attribute("it").Value;
                            string value2 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString("x");
                            xelement.Attribute("it").Value = (xelement.Attribute("ft").Value = (xelement.Attribute("ut").Value = value2));
                            bool flag3 = !string.IsNullOrEmpty(base64StringRandom);
                            if (flag3)
                            {
                                text = xelement.Attribute("codePath").Value;
                                bool flag4 = text.StartsWith("/data/app/");
                                if (flag4)
                                {
                                    xelement.Attribute("codePath").Value = "/data/app/" + text2 + "-" + base64StringRandom;
                                    xelement.Attribute("nativeLibraryPath").Value = string.Concat(new string[]
                                    {
                                        "/data/app/",
                                        text2,
                                        "-",
                                        base64StringRandom,
                                        "/lib"
                                    });
                                }
                                else
                                {
                                    text = string.Empty;
                                }
                            }
                            bool flag5 = !string.IsNullOrEmpty(userId);
                            if (flag5)
                            {
                                xelement.Attribute("userId").Value = userId;
                            }
                        }
                    }
                }
                xdocument.Save(xmlPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Edit Attribute exception: " + ex.Message);
            }
            return text;
        }
        public static void editDateTimeInstallGooglePackages(string xmlPath, params string[] packageNameList)
        {
            try
            {
                XDocument xdocument = XDocument.Load(xmlPath);
                for (int i = 0; i < packageNameList.Length; i++)
                {
                    XElement xelement = xdocument.XPathSelectElement("//package[@name='" + packageNameList[i] + "']");
                    string value = xelement.Attribute("it").Value;
                    string value2 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString("x");
                    xelement.Attribute("it").Value = (xelement.Attribute("ft").Value = (xelement.Attribute("ut").Value = value2));
                }
                xdocument.Save(xmlPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Edit Attribute exception: " + ex.Message);
            }
        }
        public static void editSettingsValue(string xmlPath, string name, string attr, string value)
        {
            try
            {
                string text = File.ReadAllText(xmlPath);
                bool flag = text.Contains("<namespaceHashes />");
                if (flag)
                {
                    File.WriteAllText(xmlPath, text.Replace("<namespaceHashes />", string.Empty));
                }
                XDocument xdocument = XDocument.Load(xmlPath);
                xdocument.XPathSelectElement("//setting[@name='" + name + "']").Attribute(attr).Value = value;
                xdocument.Save(xmlPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Edit Attribute exception: " + ex.Message);
            }
        }
        public static void addOrEditSettingsValue(string xmlPath, string name, string attr, string value)
        {
            try
            {
                XDocument xdocument = XDocument.Load(xmlPath);
                XElement xelement = xdocument.XPathSelectElement("//setting[@name='" + name + "']");
                bool flag = xelement != null;
                if (flag)
                {
                    xelement.Attribute(attr).Value = value;
                }
                else
                {
                    XElement root = xdocument.Root;
                    XElement xelement2 = new XElement("setting");
                    xelement2.SetAttributeValue("id", (int)XmlService.GetAvaiableId(xdocument));
                    xelement2.SetAttributeValue("name", name);
                    xelement2.SetAttributeValue(attr, value);
                    xelement2.SetAttributeValue("package", "root");
                    root.Add(xelement2);
                }
                xdocument.Save(xmlPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Edit Attribute exception: " + ex.Message);
            }
        }
        private static uint GetAvaiableId(object doc)
        {
            List<XElement> list = ((XNode)doc).XPathSelectElements("//setting").ToList<XElement>();
            int num = 0;
            foreach (XElement xelement in list)
            {
                int num2 = Convert.ToInt32(xelement.Attribute("id").Value);
                bool flag = num2 > num;
                if (flag)
                {
                    num = num2;
                }
            }
            return (uint)(num + 1);
        }
        public static void deleteSettingsByName(string xmlPath, string name)
        {
            try
            {
                XDocument xdocument = XDocument.Load(xmlPath);
                XElement xelement = xdocument.XPathSelectElement("//setting[@name='" + name + "']");
                if (xelement != null)
                {
                    xelement.Remove();
                }
                xdocument.Save(xmlPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Edit Attribute exception: " + ex.Message);
            }
        }
        public static Dictionary<string, int> getCoordinateDumpNodeByAttr(string rawXml, string attr, string attrValue)
        {
            Dictionary<string, int> dictionary = null;
            XmlDocument xmlDocument = new XmlDocument();
            try
            {
                xmlDocument.LoadXml(rawXml.ToLower());
                XmlNode xmlNode = xmlDocument.SelectNodes(string.Concat(new string[]
                {
                    "//node[@",
                    attr,
                    "='",
                    attrValue.ToLower(),
                    "']"
                })).Item(0);
                bool flag = xmlNode != null;
                if (flag)
                {
                    dictionary = new Dictionary<string, int>();
                    string[] array = xmlNode.Attributes["bounds"].Value.Split(new char[]
                    {
                        '[',
                        ']',
                        ','
                    }, StringSplitOptions.RemoveEmptyEntries);
                    int value = RandomService.randomInRange(Convert.ToInt32(array[0]) + 20, Convert.ToInt32(array[2]) - 20);
                    int value2 = RandomService.randomInRange(Convert.ToInt32(array[1]) + 20, Convert.ToInt32(array[3]) - 20);
                    dictionary.Add("x", value);
                    dictionary.Add("y", value2);
                }
            }
            catch (Exception)
            {
                dictionary = null;
            }
            return dictionary;
        }
        public static List<Dictionary<string, int>> GetAllCoordinateDumpNodeByAttr(string rawXml, string attr, string attrValue)
        {
            List<Dictionary<string, int>> list = new List<Dictionary<string, int>>();
            XmlDocument xmlDocument = new XmlDocument();
            try
            {
                xmlDocument.LoadXml(rawXml.ToLower());
                foreach (object obj in xmlDocument.SelectNodes(string.Concat(new string[]
                {
                    "//node[@",
                    attr,
                    "='",
                    attrValue.ToLower(),
                    "']"
                })))
                {
                    XmlNode xmlNode = (XmlNode)obj;
                    bool flag = xmlNode != null;
                    if (flag)
                    {
                        Dictionary<string, int> dictionary = new Dictionary<string, int>();
                        string[] array = xmlNode.Attributes["bounds"].Value.Split(new char[]
                        {
                            '[',
                            ']',
                            ','
                        }, StringSplitOptions.RemoveEmptyEntries);
                        int value = RandomService.randomInRange(Convert.ToInt32(array[0]) + 20, Convert.ToInt32(array[2]) - 20);
                        int value2 = RandomService.randomInRange(Convert.ToInt32(array[1]) + 20, Convert.ToInt32(array[3]) - 20);
                        dictionary.Add("x", value);
                        dictionary.Add("y", value2);
                        list.Add(dictionary);
                    }
                }
            }
            catch (Exception)
            {
                list = null;
            }
            return list;
        }
        public static string getGAID(string rawXML)
        {
            string result;
            try
            {
                XmlDocument xmlDocument = new XmlDocument();
                rawXML = rawXML.Substring(rawXML.LastIndexOf('?') + 2).Trim(new char[]
                {
                    '\t'
                });
                xmlDocument.LoadXml(rawXML);
                result = xmlDocument.SelectNodes("//string[@name='adid_key']").Item(0).InnerText;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                result = string.Empty;
            }
            return result;
        }
        public static List<XElement> getElementsByAttributeValue(string xmlPath, string attr, string attrValue, XElement xParent = null)
        {
            List<XElement> result;
            try
            {
                IEnumerable<XElement> source = XDocument.Load(xmlPath).Descendants();
                bool flag = xParent != null;
                if (flag)
                {
                    source = xParent.Descendants();
                }
                result = (from e in source
                          where e.Attribute(attr) != null && e.Attribute(attr).Value.Equals(attrValue)
                          select e).ToList<XElement>();
            }
            catch (Exception)
            {
                result = null;
            }
            return result;
        }
        public static XDocument LoadDocumentFromResource(string resourceFullName)
        {
            XDocument result;
            using (TextReader textReader = new StreamReader(resourceFullName))
            {
                result = XDocument.Parse(textReader.ReadToEnd());
            }
            return result;
        }
    }
}
