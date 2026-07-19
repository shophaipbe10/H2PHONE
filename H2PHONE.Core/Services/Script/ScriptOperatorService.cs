using H2PHONE.Core.Enums;
using H2PHONE.Core.Services.ADB;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.RandomInfo;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace H2PHONE.Core.Services.Script
{
    public class ScriptOperatorService
    {
        public static string normalizeCode(string[] linesOfCode)
        {
            StringBuilder stringBuilder = new StringBuilder();
            foreach (string text in from c in linesOfCode
                                    where !string.IsNullOrEmpty(c)
                                    select c)
            {
                int num = text.Trim().IndexOf('#');
                bool flag = num != 0;
                if (flag)
                {
                    stringBuilder.AppendFormat("{0};", ((num <= 0) ? text : text.Remove(num)).Trim());
                }
            }
            return stringBuilder.ToString();
        }
        public ScriptOperatorService(string deviceId, Action<string> callBack, CancellationToken token)
        {
            this.deviceId = deviceId;
            this.callBack = callBack;
            this.token = token;
        }
        public static void touch(int x, int y, string deviceId, int delay = 0)
        {
            ADBService.inputTapEvent(x, y, deviceId);
            Thread.Sleep(delay);
        }
        public static void key(string keyCode, string deviceId)
        {
            ADBService.inputKeyEvent(keyCode, deviceId);
        }
        public static void send(string text, string deviceId, bool sendTextInBlock = true)
        {
            if (sendTextInBlock)
            {
                bool flag = text.Contains(' ');
                if (flag)
                {
                    string[] array = text.Split(new char[]
                    {
                        ' '
                    });
                    for (int i = 0; i < array.Length; i++)
                    {
                        ADBService.inputTextEvent(array[i], deviceId, 0);
                        Thread.Sleep(RandomService.randomInRange(200, 500));
                        bool flag2 = i != array.Length - 1;
                        if (flag2)
                        {
                            ADBService.inputTextEvent(" ", deviceId, 0);
                        }
                    }
                }
                else
                {
                    int num = text.Length / 3;
                    for (int j = 0; j < 3; j++)
                    {
                        string empty = string.Empty;
                        ADBService.inputTextEvent((j == 2) ? text.Substring(j * num) : text.Substring(j * num, num), deviceId, 0);
                        Thread.Sleep(RandomService.randomInRange(300, 600));
                    }
                }
            }
            else
            {
                for (int k = 0; k < text.Length; k++)
                {
                    ADBService.inputCharEvent(text[k], deviceId);
                    Thread.Sleep(RandomService.randomInRange(11, 111));
                }
            }
        }
        public static void swipeRandom(int numOfSwipe, int minSpeed, int maxSpeed, string deviceId)
        {
            for (int i = 0; i < numOfSwipe; i++)
            {
                ADBService.inputSwipeEvent(RandomService.randomInRange(500, 700), RandomService.randomInRange(1000, 1400), RandomService.randomInRange(850, 950), RandomService.randomInRange(500, 750), RandomService.randomInRange(minSpeed, maxSpeed), deviceId);
            }
        }
        public static void swipe(int x1, int y1, int x2, int y2, int duration, string deviceId)
        {
            ADBService.inputSwipeEvent(x1, y1, x2, y2, duration, deviceId);
        }
        public static bool touchByText(string text, string deviceId)
        {
            Dictionary<string, int> dictionary = ScriptOperatorService.findViewLocation(text, deviceId);
            bool flag = dictionary != null;
            bool result;
            if (flag)
            {
                ADBService.inputTapEvent(dictionary["x"], dictionary["y"], deviceId);
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }
        public static bool touchByTextOnlyOne(string text, string deviceId)
        {
            Dictionary<string, int> dictionary = ScriptOperatorService.findViewLocationOnlyOne(text, deviceId);
            bool flag = dictionary != null;
            bool result;
            if (flag)
            {
                ADBService.inputTapEvent(dictionary["x"], dictionary["y"], deviceId);
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }
        public static bool touchByText(List<string> text_list, string deviceId)
        {
            Dictionary<string, int> dictionary = ScriptOperatorService.findViewLocation(text_list, deviceId);
            bool flag = dictionary != null;
            bool result;
            if (flag)
            {
                ADBService.inputTapEvent(dictionary["x"], dictionary["y"], deviceId);
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }
        public static bool waitByText(string text, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool flag = false;
            retryTimes++;
            while (!flag && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                bool flag2 = ADBService.checkUIDumpSuccess(deviceId);
                if (flag2)
                {
                    flag = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId).ToLower().Contains(text.ToLower());
                }
            }
            return flag;
        }
        public static string findByText(string[] text, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool flag = false;
            retryTimes++;
            string result = "";
            while (!flag && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                bool flag2 = !ADBService.checkUIDumpSuccess(deviceId);
                if (!flag2)
                {
                    string dumpXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    bool flag3;
                    flag = (flag3 = Array.Exists<string>(text, (string c) => dumpXml.Contains(c)));
                    if (flag3)
                    {
                        result = text[Array.FindIndex<string>(text, (string c) => dumpXml.Contains(c))];
                    }
                }
            }
            return result;
        }
        public static bool waitByTextEx(string text, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool flag = false;
            retryTimes++;
            while (!flag && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                bool flag2 = ADBService.checkUIDumpSuccess(deviceId);
                if (flag2)
                {
                    flag = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId).ToLower().Contains(text.ToLower());
                }
            }
            return flag;
        }
        public static string waitByMultipleText(List<string> text_list, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            string result = string.Empty;
            bool flag = false;
            retryTimes++;
            while (!flag && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                bool flag2 = !ADBService.checkUIDumpSuccess(deviceId);
                if (!flag2)
                {
                    string text = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    foreach (string text2 in text_list)
                    {
                        bool flag3;
                        flag = (flag3 = text.ToLower().Contains(text2.ToLower()));
                        if (flag3)
                        {
                            result = text2;
                            break;
                        }
                    }
                }
            }
            return result;
        }
        public static string getGmailFromScreen(string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            string result = string.Empty;
            bool flag = false;
            retryTimes++;
            while (!flag && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                bool flag2 = ADBService.checkUIDumpSuccess(deviceId);
                if (flag2)
                {
                    string input = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    Match match = new Regex("[a-z0-9]*@gmail.com").Match(input);
                    bool flag3 = match != null && match.Success;
                    if (flag3)
                    {
                        result = match.Value;
                        break;
                    }
                }
            }
            return result;
        }
        public static void roll(int begin, int end, string deviceId)
        {
            ADBService.inputRollEvent(begin, end, deviceId);
        }
        public static string GetDumpScreen(string deviceId)
        {
            int num = 10;
            for (; ; )
            {
                bool flag = num-- > 0;
                if (!flag)
                {
                    goto IL_2E;
                }
                bool flag2 = ADBService.checkUIDumpSuccess(deviceId);
                if (flag2)
                {
                    break;
                }
                Thread.Sleep(500);
            }
            return ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
        IL_2E:
            return string.Empty;
        }
        public static string FindByMultipleText(List<string> text_list, string dump)
        {
            string result = string.Empty;
            foreach (string text in text_list)
            {
                bool flag = dump.ToLower().Contains(text.ToLower());
                if (flag)
                {
                    result = text;
                    break;
                }
            }
            return result;
        }
        public static List<Dictionary<string, int>> FindListViewLocation(string dump, string text)
        {
            List<Dictionary<string, int>> allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "text", text);
            bool flag = allCoordinateDumpNodeByAttr == null;
            if (flag)
            {
                allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "content-desc", text);
            }
            bool flag2 = allCoordinateDumpNodeByAttr == null;
            if (flag2)
            {
                allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "resource-id", text);
            }
            return allCoordinateDumpNodeByAttr;
        }
        public static Dictionary<string, int> findViewLocation(string attrValue, string deviceId)
        {
            int num = 8;
            Dictionary<string, int> dictionary = null;
            while (dictionary == null && num-- > 0)
            {
                bool flag = ADBService.checkUIDumpSuccess(deviceId);
                if (flag)
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue);
                    bool flag2 = dictionary == null;
                    if (flag2)
                    {
                        dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue);
                    }
                    bool flag3 = dictionary == null;
                    if (flag3)
                    {
                        dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue);
                    }
                }
                else
                {
                    Thread.Sleep(500);
                }
            }
            return dictionary;
        }
        public static Dictionary<string, int> findViewLocationOnlyOne(string attrValue, string deviceId)
        {
            int i = 8;
            Dictionary<string, int> dictionary = null;
            while (i > 0)
            {
                bool flag = ADBService.checkUIDumpSuccess(deviceId);
                if (flag)
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue);
                    bool flag2 = dictionary == null;
                    if (flag2)
                    {
                        dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue);
                    }
                    bool flag3 = dictionary == null;
                    if (flag3)
                    {
                        dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue);
                    }
                    break;
                }
            }
            return dictionary;
        }
        public static Dictionary<string, int> findViewLocation(List<string> text_list, string deviceId)
        {
            int num = 8;
            Dictionary<string, int> dictionary = null;
            while (dictionary == null && num-- > 0)
            {
                bool flag = ADBService.checkUIDumpSuccess(deviceId);
                if (flag)
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    foreach (string attrValue in text_list)
                    {
                        dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue);
                        bool flag2 = dictionary == null;
                        if (flag2)
                        {
                            dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue);
                        }
                        bool flag3 = dictionary == null;
                        if (flag3)
                        {
                            dictionary = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue);
                        }
                        bool flag4 = dictionary != null;
                        if (flag4)
                        {
                            break;
                        }
                    }
                }
                else
                {
                    Thread.Sleep(500);
                }
            }
            return dictionary;
        }
        public static Point touchSpecificControlS9(ControlCoordinator control, string deviceId, int customX = 0, int customY = 0)
        {
            int num = 0;
            int num2 = 0;
            switch (control)
            {
                case ControlCoordinator.GooglePlaySigninButton:
                    num = RandomService.randomInRange(550, 880);
                    num2 = RandomService.randomInRange(1920, 2000);
                    break;
                case ControlCoordinator.CreateAccountButton:
                    num = RandomService.randomInRange(120, 360);
                    num2 = RandomService.randomInRange(2610, 2670);
                    break;
                case ControlCoordinator.ForMySelfButton:
                    num = RandomService.randomInRange(123, 333);
                    num2 = RandomService.randomInRange(2085, 2165);
                    break;
                case ControlCoordinator.ForMySelfButtonNew:
                    num = RandomService.randomInRange(123, 333);
                    num2 = RandomService.randomInRange(2250, 2330);
                    break;
                case ControlCoordinator.NextButton:
                    num = RandomService.randomInRange(1100, 1250);
                    num2 = RandomService.randomInRange(2620, 2670);
                    break;
                case ControlCoordinator.FirstNameTextBox:
                    num = RandomService.randomInRange(200, 1200);
                    num2 = RandomService.randomInRange(790, 910);
                    break;
                case ControlCoordinator.LastNameTextBox:
                    num = RandomService.randomInRange(200, 1200);
                    num2 = RandomService.randomInRange(1080, 1200);
                    break;
                case ControlCoordinator.MonthDropdownlist:
                    num = RandomService.randomInRange(160, 420);
                    num2 = RandomService.randomInRange(800, 920);
                    break;
                case ControlCoordinator.MonthListMenu:
                    num = RandomService.randomInRange(200, 1200);
                    num2 = RandomService.randomInRange(275, 2600);
                    break;
                case ControlCoordinator.DayTextBox:
                    num = RandomService.randomInRange(600, 850);
                    num2 = RandomService.randomInRange(800, 920);
                    break;
                case ControlCoordinator.YearTextBox:
                    num = RandomService.randomInRange(1020, 1300);
                    num2 = RandomService.randomInRange(800, 920);
                    break;
                case ControlCoordinator.GenderDropdownlist:
                    num = RandomService.randomInRange(300, 1000);
                    num2 = RandomService.randomInRange(1050, 1165);
                    break;
                case ControlCoordinator.GenderListMenu:
                    num = RandomService.randomInRange(250, 1200);
                    num2 = RandomService.randomInRangeButExclude(1070, 1410, 1200, 1265);
                    break;
                case ControlCoordinator.TheFirstEmailOpion:
                    num = RandomService.randomInRange(180, 555);
                    num2 = RandomService.randomInRangeButExclude(770, 1100, 900, 950);
                    break;
                case ControlCoordinator.TheThirdEmailOption:
                    num = RandomService.randomInRange(300, 850);
                    num2 = RandomService.randomInRange(1150, 1280);
                    break;
                case ControlCoordinator.DesiredEmailOption:
                    num = RandomService.randomInRange(300, 850);
                    num2 = RandomService.randomInRange(1430, 1530);
                    break;
                case ControlCoordinator.CustomEmailTextBox:
                    num = RandomService.randomInRange(300, 850);
                    num2 = RandomService.randomInRange(875, 1000);
                    break;
                case ControlCoordinator.RepasswordTextBox:
                    num = RandomService.randomInRange(125, 250);
                    num2 = RandomService.randomInRange(970, 1070);
                    break;
                case ControlCoordinator.ShowPasswordCheckBox:
                    num = RandomService.randomInRange(120, 450);
                    num2 = RandomService.randomInRange(1090, 1125);
                    break;
                case ControlCoordinator.HeaderLogoGoogleSquare:
                    num = RandomService.randomInRange(660, 1000);
                    num2 = RandomService.randomInRange(200, 500);
                    break;
                case ControlCoordinator.SkipButton:
                    num = RandomService.randomInRange(100, 180);
                    num2 = RandomService.randomInRange(2620, 2670);
                    break;
                case ControlCoordinator.AgreeButton:
                    num = RandomService.randomInRange(1100, 1250);
                    num2 = RandomService.randomInRange(2620, 2670);
                    break;
                case ControlCoordinator.SelectTheFirstEmailFromAccounts:
                    num = RandomService.randomInRange(150, 500);
                    num2 = RandomService.randomInRange(450, 550);
                    break;
                case ControlCoordinator.GoogleAccountButton:
                    num = RandomService.randomInRange(230, 780);
                    num2 = RandomService.randomInRange(560, 700);
                    break;
                case ControlCoordinator.GetStartedButton:
                    num = RandomService.randomInRange(550, 900);
                    num2 = RandomService.randomInRange(2525, 2600);
                    break;
                case ControlCoordinator.GoogleAccountMenuButton:
                    num = RandomService.randomInRange(850, 1000);
                    num2 = RandomService.randomInRange(1800, 1900);
                    break;
                case ControlCoordinator.SecurityMenuButton:
                    num = RandomService.randomInRange(220, 700);
                    num2 = RandomService.randomInRange(1510, 1580);
                    break;
                case ControlCoordinator.AddRecoveryEmailButton:
                    num = RandomService.randomInRange(100, 700);
                    num2 = RandomService.randomInRange(1555, 1666);
                    break;
                case ControlCoordinator.PasswordRecoveryTextBox:
                    num = RandomService.randomInRange(250, 1200);
                    num2 = RandomService.randomInRange(1020, 1140);
                    break;
                case ControlCoordinator.EmailOrPhone:
                    num = RandomService.randomInRange(200, 800);
                    num2 = RandomService.randomInRange(640, 770);
                    break;
                case ControlCoordinator.Password:
                    num = RandomService.randomInRange(200, 800);
                    num2 = RandomService.randomInRange(700, 810);
                    break;
            }
            bool flag = customX != 0 && customY != 0;
            if (flag)
            {
                num = customX;
                num2 = customY;
            }
            Console.WriteLine("Touch control {0} at ({1},{2})", control.ToString(), num, num2);
            ADBService.inputTapEvent(num, num2, deviceId);
            Thread.Sleep(RandomService.randomInRange(111, 555));
            return new Point(num, num2);
        }
        public static Point findBoundOfSpecificControl(string textOfControl, string deviceId, int retryTimes = 5)
        {
            int num = -1;
            Point point = new Point(0, 0);
            Point point2 = new Point(0, 0);
            retryTimes++;
            while (num < 0 && retryTimes-- > 0)
            {
                bool flag = ADBService.checkUIDumpSuccess(deviceId);
                if (flag)
                {
                    string text = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    num = text.IndexOf(textOfControl);
                    bool flag2 = num > 0;
                    if (flag2)
                    {
                        string value = "[";
                        string value2 = " />";
                        int num2 = text.IndexOf(value, num);
                        string[] array = text.Substring(num2, text.IndexOf(value2, num) - 1 - num2).Replace("][", ",").Replace("[", string.Empty).Replace("]", string.Empty).Split(new char[]
                        {
                            ','
                        });
                        point.X = int.Parse(array[0]);
                        point.Y = int.Parse(array[1]);
                        point2.X = int.Parse(array[2]);
                        point2.Y = int.Parse(array[3]);
                    }
                }
            }
            return new Point((point.X + point2.X) / 2, (point.Y + point2.Y) / 2);
        }
        private object deviceId = string.Empty;
        private object callBack;
        private CancellationToken token;
    }
}
