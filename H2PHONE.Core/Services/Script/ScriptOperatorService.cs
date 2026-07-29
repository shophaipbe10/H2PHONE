
using H2PHONE.Core.Enums;
using H2PHONE.Core.Services.Android;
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
            foreach (string codeLine in from c in linesOfCode
                                    where !string.IsNullOrEmpty(c)
                                    select c)
            {
                int commentIndex = codeLine.Trim().IndexOf('#');
                                if (commentIndex != 0)
                {
                    stringBuilder.AppendFormat("{0};", ((commentIndex <= 0) ? codeLine : codeLine.Remove(commentIndex)).Trim());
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
        public static void send(string inputText, string deviceId, bool sendTextInBlock = true)
        {
            if (sendTextInBlock)
            {
                                if (inputText.Contains(' '))
                {
                    string[] words = inputText.Split(new char[]
                    {
                        ' '
                    });
                    for (int i = 0; i < words.Length; i++)
                    {
                        ADBService.inputTextEvent(words[i], deviceId, 0);
                        Thread.Sleep(RandomService.RandomInRange(200, 500));
                                                if (i != words.Length - 1)
                        {
                            ADBService.inputTextEvent(" ", deviceId, 0);
                        }
                    }
                }
                else
                {
                    int chunkLength = inputText.Length / 3;
                    for (int j = 0; j < 3; j++)
                    {
                        string empty = string.Empty;
                        ADBService.inputTextEvent((j == 2) ? inputText.Substring(j * chunkLength) : inputText.Substring(j * chunkLength, chunkLength), deviceId, 0);
                        Thread.Sleep(RandomService.RandomInRange(300, 600));
                    }
                }
            }
            else
            {
                for (int k = 0; k < inputText.Length; k++)
                {
                    ADBService.inputCharEvent(inputText[k], deviceId);
                    Thread.Sleep(RandomService.RandomInRange(11, 111));
                }
            }
        }
        public static void swipeRandom(int numOfSwipe, int minSpeed, int maxSpeed, string deviceId)
        {
            for (int i = 0; i < numOfSwipe; i++)
            {
                ADBService.inputSwipeEvent(RandomService.RandomInRange(500, 700), RandomService.RandomInRange(1000, 1400), RandomService.RandomInRange(850, 950), RandomService.RandomInRange(500, 750), RandomService.RandomInRange(minSpeed, maxSpeed), deviceId);
            }
        }
        public static void swipe(int x1, int y1, int x2, int y2, int duration, string deviceId)
        {
            ADBService.inputSwipeEvent(x1, y1, x2, y2, duration, deviceId);
        }
        public static bool touchByText(string targetText, string deviceId)
        {
            Dictionary<string, int> coordinates = ScriptOperatorService.findViewLocation(targetText, deviceId);
            bool isTextFound = coordinates != null;
            bool result;
            if (isTextFound)
            {
                ADBService.inputTapEvent(coordinates!["x"], coordinates!["y"], deviceId);
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }
        public static bool touchByTextOnlyOne(string targetText, string deviceId)
        {
            Dictionary<string, int> coordinates = ScriptOperatorService.findViewLocationOnlyOne(targetText, deviceId);
            bool isTextFound = coordinates != null;
            bool result;
            if (isTextFound)
            {
                ADBService.inputTapEvent(coordinates!["x"], coordinates!["y"], deviceId);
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
            Dictionary<string, int> coordinates = ScriptOperatorService.findViewLocation(text_list, deviceId);
            bool isTextFound = coordinates != null;
            bool result;
            if (isTextFound)
            {
                ADBService.inputTapEvent(coordinates!["x"], coordinates!["y"], deviceId);
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }
        public static bool waitByText(string targetText, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool isTextFound = false;
            retryTimes++;
            while (!isTextFound && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    isTextFound = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId).ToLower().Contains(targetText.ToLower());
                }
            }
            return isTextFound;
        }
        public static string findByText(string[] candidateTexts, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool isTextFound = false;
            retryTimes++;
            string result = "";
            while (!isTextFound && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                                if (!(!ADBService.checkUIDumpSuccess(deviceId)))
                {
                    string dumpXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    bool isCurrentTextFound;
                    isTextFound = (isCurrentTextFound = Array.Exists<string>(candidateTexts, (string c) => dumpXml.Contains(c)));
                    if (isCurrentTextFound)
                    {
                        result = candidateTexts[Array.FindIndex<string>(candidateTexts, (string c) => dumpXml.Contains(c))];
                    }
                }
            }
            return result;
        }
        public static bool waitByTextEx(string targetText, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            bool isTextFound = false;
            retryTimes++;
            while (!isTextFound && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    isTextFound = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId).ToLower().Contains(targetText.ToLower());
                }
            }
            return isTextFound;
        }
        public static string waitByMultipleText(List<string> text_list, string deviceId, int retryTimes = 5, int delayTime = 1000)
        {
            string result = string.Empty;
            bool isTextFound = false;
            retryTimes++;
            while (!isTextFound && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                                if (!(!ADBService.checkUIDumpSuccess(deviceId)))
                {
                    string uiDumpXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    foreach (string expectedText in text_list)
                    {
                        bool isCurrentTextFound;
                        isTextFound = (isCurrentTextFound = uiDumpXml.ToLower().Contains(expectedText.ToLower()));
                        if (isCurrentTextFound)
                        {
                            result = expectedText;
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
            bool isTextFound = false;
            retryTimes++;
            while (!isTextFound && retryTimes-- > 0)
            {
                Thread.Sleep(delayTime);
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    string input = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    Match match = new Regex("[a-z0-9]*@gmail.com").Match(input);
                                        if (match != null && match.Success)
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
            int remainingAttempts = 10;
            for (; ; )
            {
                                if (!(remainingAttempts-- > 0))
                {
                    goto IL_2E;
                }
                                if (ADBService.checkUIDumpSuccess(deviceId))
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
            foreach (string expectedText in text_list)
            {
                                if (dump.ToLower().Contains(expectedText.ToLower()))
                {
                    result = expectedText;
                    break;
                }
            }
            return result;
        }
        public static List<Dictionary<string, int>> FindListViewLocation(string dump, string targetText)
        {
            List<Dictionary<string, int>> allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "text", targetText)!;
                        if (allCoordinateDumpNodeByAttr == null)
            {
                allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "content-desc", targetText)!;
            }
                        if (allCoordinateDumpNodeByAttr == null)
            {
                allCoordinateDumpNodeByAttr = XmlService.GetAllCoordinateDumpNodeByAttr(dump, "resource-id", targetText)!;
            }
            return allCoordinateDumpNodeByAttr;
        }
        public static Dictionary<string, int> findViewLocation(string attrValue, string deviceId)
        {
            int remainingAttempts = 8;
            Dictionary<string, int> coordinates = null!;
            while (coordinates == null && remainingAttempts-- > 0)
            {
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue)!;
                                        if (coordinates == null)
                    {
                        coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue)!;
                    }
                                        if (coordinates == null)
                    {
                        coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue)!;
                    }
                }
                else
                {
                    Thread.Sleep(500);
                }
            }
            return coordinates!;
        }
        public static Dictionary<string, int> findViewLocationOnlyOne(string attrValue, string deviceId)
        {
            int i = 8;
            Dictionary<string, int> coordinates = null!;
            while (i > 0)
            {
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue)!;
                                        if (coordinates == null)
                    {
                        coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue)!;
                    }
                                        if (coordinates == null)
                    {
                        coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue)!;
                    }
                    break;
                }
            }
            return coordinates!;
        }
        public static Dictionary<string, int> findViewLocation(List<string> text_list, string deviceId)
        {
            int remainingAttempts = 8;
            Dictionary<string, int> coordinates = null!;
            while (coordinates == null && remainingAttempts-- > 0)
            {
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    string rawXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    foreach (string attrValue in text_list)
                    {
                        coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "text", attrValue)!;
                                                if (coordinates == null)
                        {
                            coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "content-desc", attrValue)!;
                        }
                                                if (coordinates == null)
                        {
                            coordinates = XmlService.getCoordinateDumpNodeByAttr(rawXml, "resource-id", attrValue)!;
                        }
                                                if (coordinates != null)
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
            return coordinates!;
        }
        public static Point touchSpecificControlS9(ControlCoordinator control, string deviceId, int customX = 0, int customY = 0)
        {
            int tapX = 0;
            int tapY = 0;
            switch (control)
            {
                case ControlCoordinator.GooglePlaySigninButton:
                    tapX = RandomService.RandomInRange(550, 880);
                    tapY = RandomService.RandomInRange(1920, 2000);
                    break;
                case ControlCoordinator.CreateAccountButton:
                    tapX = RandomService.RandomInRange(120, 360);
                    tapY = RandomService.RandomInRange(2610, 2670);
                    break;
                case ControlCoordinator.ForMySelfButton:
                    tapX = RandomService.RandomInRange(123, 333);
                    tapY = RandomService.RandomInRange(2085, 2165);
                    break;
                case ControlCoordinator.ForMySelfButtonNew:
                    tapX = RandomService.RandomInRange(123, 333);
                    tapY = RandomService.RandomInRange(2250, 2330);
                    break;
                case ControlCoordinator.NextButton:
                    tapX = RandomService.RandomInRange(1100, 1250);
                    tapY = RandomService.RandomInRange(2620, 2670);
                    break;
                case ControlCoordinator.FirstNameTextBox:
                    tapX = RandomService.RandomInRange(200, 1200);
                    tapY = RandomService.RandomInRange(790, 910);
                    break;
                case ControlCoordinator.LastNameTextBox:
                    tapX = RandomService.RandomInRange(200, 1200);
                    tapY = RandomService.RandomInRange(1080, 1200);
                    break;
                case ControlCoordinator.MonthDropdownlist:
                    tapX = RandomService.RandomInRange(160, 420);
                    tapY = RandomService.RandomInRange(800, 920);
                    break;
                case ControlCoordinator.MonthListMenu:
                    tapX = RandomService.RandomInRange(200, 1200);
                    tapY = RandomService.RandomInRange(275, 2600);
                    break;
                case ControlCoordinator.DayTextBox:
                    tapX = RandomService.RandomInRange(600, 850);
                    tapY = RandomService.RandomInRange(800, 920);
                    break;
                case ControlCoordinator.YearTextBox:
                    tapX = RandomService.RandomInRange(1020, 1300);
                    tapY = RandomService.RandomInRange(800, 920);
                    break;
                case ControlCoordinator.GenderDropdownlist:
                    tapX = RandomService.RandomInRange(300, 1000);
                    tapY = RandomService.RandomInRange(1050, 1165);
                    break;
                case ControlCoordinator.GenderListMenu:
                    tapX = RandomService.RandomInRange(250, 1200);
                    tapY = RandomService.RandomInRangeButExclude(1070, 1410, 1200, 1265);
                    break;
                case ControlCoordinator.TheFirstEmailOpion:
                    tapX = RandomService.RandomInRange(180, 555);
                    tapY = RandomService.RandomInRangeButExclude(770, 1100, 900, 950);
                    break;
                case ControlCoordinator.TheThirdEmailOption:
                    tapX = RandomService.RandomInRange(300, 850);
                    tapY = RandomService.RandomInRange(1150, 1280);
                    break;
                case ControlCoordinator.DesiredEmailOption:
                    tapX = RandomService.RandomInRange(300, 850);
                    tapY = RandomService.RandomInRange(1430, 1530);
                    break;
                case ControlCoordinator.CustomEmailTextBox:
                    tapX = RandomService.RandomInRange(300, 850);
                    tapY = RandomService.RandomInRange(875, 1000);
                    break;
                case ControlCoordinator.RepasswordTextBox:
                    tapX = RandomService.RandomInRange(125, 250);
                    tapY = RandomService.RandomInRange(970, 1070);
                    break;
                case ControlCoordinator.ShowPasswordCheckBox:
                    tapX = RandomService.RandomInRange(120, 450);
                    tapY = RandomService.RandomInRange(1090, 1125);
                    break;
                case ControlCoordinator.HeaderLogoGoogleSquare:
                    tapX = RandomService.RandomInRange(660, 1000);
                    tapY = RandomService.RandomInRange(200, 500);
                    break;
                case ControlCoordinator.SkipButton:
                    tapX = RandomService.RandomInRange(100, 180);
                    tapY = RandomService.RandomInRange(2620, 2670);
                    break;
                case ControlCoordinator.AgreeButton:
                    tapX = RandomService.RandomInRange(1100, 1250);
                    tapY = RandomService.RandomInRange(2620, 2670);
                    break;
                case ControlCoordinator.SelectTheFirstEmailFromAccounts:
                    tapX = RandomService.RandomInRange(150, 500);
                    tapY = RandomService.RandomInRange(450, 550);
                    break;
                case ControlCoordinator.GoogleAccountButton:
                    tapX = RandomService.RandomInRange(230, 780);
                    tapY = RandomService.RandomInRange(560, 700);
                    break;
                case ControlCoordinator.GetStartedButton:
                    tapX = RandomService.RandomInRange(550, 900);
                    tapY = RandomService.RandomInRange(2525, 2600);
                    break;
                case ControlCoordinator.GoogleAccountMenuButton:
                    tapX = RandomService.RandomInRange(850, 1000);
                    tapY = RandomService.RandomInRange(1800, 1900);
                    break;
                case ControlCoordinator.SecurityMenuButton:
                    tapX = RandomService.RandomInRange(220, 700);
                    tapY = RandomService.RandomInRange(1510, 1580);
                    break;
                case ControlCoordinator.AddRecoveryEmailButton:
                    tapX = RandomService.RandomInRange(100, 700);
                    tapY = RandomService.RandomInRange(1555, 1666);
                    break;
                case ControlCoordinator.PasswordRecoveryTextBox:
                    tapX = RandomService.RandomInRange(250, 1200);
                    tapY = RandomService.RandomInRange(1020, 1140);
                    break;
                case ControlCoordinator.EmailOrPhone:
                    tapX = RandomService.RandomInRange(200, 800);
                    tapY = RandomService.RandomInRange(640, 770);
                    break;
                case ControlCoordinator.Password:
                    tapX = RandomService.RandomInRange(200, 800);
                    tapY = RandomService.RandomInRange(700, 810);
                    break;
            }
                        if (customX != 0 && customY != 0)
            {
                tapX = customX;
                tapY = customY;
            }
            Console.WriteLine("Touch control {0} at ({1},{2})", control.ToString(), tapX, tapY);
            ADBService.inputTapEvent(tapX, tapY, deviceId);
            Thread.Sleep(RandomService.RandomInRange(111, 555));
            return new Point(tapX, tapY);
        }
        public static Point findBoundOfSpecificControl(string textOfControl, string deviceId, int retryTimes = 5)
        {
            int controlIndex = -1;
            Point point = new Point(0, 0);
            Point point2 = new Point(0, 0);
            retryTimes++;
            while (controlIndex < 0 && retryTimes-- > 0)
            {
                                if (ADBService.checkUIDumpSuccess(deviceId))
                {
                    string uiDumpXml = ADBService.readFromFile("/sdcard/window_dump.xml", deviceId);
                    controlIndex = uiDumpXml.IndexOf(textOfControl);
                                        if (controlIndex > 0)
                    {
                        string value = "[";
                        string value2 = " />";
                        int boundsStartIndex = uiDumpXml.IndexOf(value, controlIndex);
                        string[] boundsCoordinates = uiDumpXml.Substring(boundsStartIndex, uiDumpXml.IndexOf(value2, controlIndex) - 1 - boundsStartIndex).Replace("][", ",").Replace("[", string.Empty).Replace("]", string.Empty).Split(new char[]
                        {
                            ','
                        });
                        point.X = int.Parse(boundsCoordinates[0]);
                        point.Y = int.Parse(boundsCoordinates[1]);
                        point2.X = int.Parse(boundsCoordinates[2]);
                        point2.Y = int.Parse(boundsCoordinates[3]);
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
