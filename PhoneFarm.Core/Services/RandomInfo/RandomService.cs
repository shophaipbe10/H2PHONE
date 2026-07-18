using PhoneFarm.Core.Models.RandomInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.RandomInfo
{
    public class RandomService
    {
        public static int randomInRange(int min, int max)
        {
            return Random.Shared.Next(min, max);
        }

       

        public static string generateSSID()
        {
            string[] array = new string[]
            {
                "Tecenco152",
                "BuffalloAKA",
                "CISCO_KOA",
                "Tenda_5GHZ",
                "FAST_JC_AK",
                "Qualcom_AKC",
                "Aruba_BOC",
                "MICRO_JSC",
                "Tenda_JKX",
                "",
                "DrayTek_JKK",
                "TOTOLINK_MOX",
                "TECHI_AIDA",
                "CISCO_57A",
                "Cambium_JUI",
                "Fortinet_10A",
                "Ubiquiti_MOX"
            };

            string[] array2 = new string[]
            {
                "_MCA",
                "_X1",
                "X2",
                "_Tollouse",
                "_MiA",
                "_Snap",
                "_JNEY",
                "_KAM",
                "_MCK",
                "",
                "_LCU",
                "_AKO",
                "",
                "_JUO"
            };

            return array[Random.Shared.Next(array.Length)]
                + array2[Random.Shared.Next(array2.Length)]
                + RandomService.randomInRange(10, 200).ToString();
        }

        public static string randomHexCharacters(int length = 1)
        {
            return new string(
                (
                    from s in Enumerable.Repeat<string>("0123456789ABCDEF", length)
                    select s[Random.Shared.Next(s.Length)]
                ).ToArray<char>()
            );
        }

        public static string generateBase64String()
        {
            string text = "/+";

            while (text.Contains('/') || text.Contains('+'))
            {
                byte[] array = new byte[16];
                Random.Shared.NextBytes(array);
                text = Convert.ToBase64String(array);
            }

            return text;
        }

        public static string getRandomStringHex16Digit()
        {
            int num = Random.Shared.Next(0, int.MaxValue);
            int num2 = Random.Shared.Next(0, int.MaxValue);

            return num.ToString("x") + num2.ToString("x");
        }

        public static string generateWifiMacAddress()
        {
            List<string> list = new List<string>();
            List<string[]> list2 = new List<string[]>();

            list2.Add(new string[]
            {
                "38",
                "e6",
                "0a"
            });

            list2.Add(new string[]
            {
                "48",
                "2c",
                "a0"
            });

            list2.Add(new string[]
            {
                "50",
                "8f",
                "4c"
            });

            list2.Add(new string[]
            {
                "7c",
                "03",
                "5e"
            });

            list2.Add(new string[]
            {
                "50",
                "a0",
                "09"
            });

            list2.Add(new string[]
            {
                "64",
                "09",
                "80"
            });

            list2.Add(new string[]
            {
                "74",
                "23",
                "44"
            });

            list2.Add(new string[]
            {
                "b4",
                "3a",
                "28"
            });

            list2.Add(new string[]
            {
                "80",
                "18",
                "a7"
            });

            list2.Add(new string[]
            {
                "88",
                "83",
                "a2"
            });

            list2.Add(new string[]
            {
                "c8",
                "19",
                "f7"
            });

            list.AddRange(list2[Random.Shared.Next(list2.Count)]);

            for (int i = 0; i < 3; i++)
            {
                list.Add(Random.Shared.Next(0, 253).ToString("x2"));
            }

            return string.Join(":", list);
        }

        public static string generateMacAddress()
        {
            List<string> list = new List<string>();

            for (int i = 0; i < 6; i++)
            {
                list.Add(Random.Shared.Next(0, 256).ToString("x2"));
            }

            return string.Join(":", list);
        }

        public static string generateRadioVersion()
        {
            string[] array = new string[]
            {
                "J410FXXS2ATF1",
                "A260FJVU6ATF1",
                "G610FDDS1CTE2",
                "J610GUBS4BTF2",
                "A260GDDS7ATH2",
                "J701FXXU6BRI2",
                "G935FXXS8ETC2",
                "J260MUBU4ASF1",
                "A307FNXXU1ASI1",
                "A015MUBU1ASLC"
            };

            string[] array2 = new string[]
            {
                "X",
                "Y",
                "Z",
                "T",
                "W"
            };

            return array[RandomService.randomInRange(0, array.Length)]
                + array2[RandomService.randomInRange(0, array2.Length)];
        }

        public static string GenerateIMSI(string MCC, string MNC)
        {
            return MCC
                + MNC
                + Random.Shared
                    .NextDouble()
                    .ToString()
                    .Substring(2, (MCC.Length + MNC.Length == 6) ? 9 : 10);
        }

        private static uint generateCheckSumICCID(object number)
        {
            int num = 0;

            for (int i = 0; i < ((string)number).Length; i++)
            {
                bool flag = i % 2 != 0 && (int)char.GetNumericValue(((string)number)[i]) * 2 >= 10;

                if (flag)
                {
                    int num2 = (int)char.GetNumericValue(((string)number)[i]) * 2;
                    num += (int)char.GetNumericValue(num2.ToString()[0])
                        + (int)char.GetNumericValue(num2.ToString()[1]);
                }
                else
                {
                    num += (int)char.GetNumericValue(((string)number)[i]);
                }
            }

            return (uint)(num * 9 % 10);
        }

        public static string generateICCID(string countryCode)
        {
            string text = "89"
                + countryCode
                + "01"
                + Random.Shared.NextDouble().ToString().Substring(2, 12);

            return text + ((int)RandomService.generateCheckSumICCID(text)).ToString();
        }

        public static string generateEID(string countryCode)
        {
            string text = "89"
                + countryCode
                + "01"
                + Random.Shared.NextDouble().ToString().Substring(2, 12);

            string text2 = text + ((int)RandomService.generateCheckSumICCID(text)).ToString();

            while (text2.Length < 32)
            {
                text2 += Random.Shared.Next(0, 9).ToString();
            }

            return text2;
        }

        public static string generatePhoneNumber(SimCarrier simCarrier = null)
        {
            string text = string.Empty;

            string text2 = RandomService.randomInRange(100000, 999999).ToString();
            Thread.Sleep(100);

            string text3 = RandomService.randomInRange(100000, 999999).ToString();
            Thread.Sleep(100);

            string text4 = RandomService.randomInRange(100000, 999999).ToString();

            text = string.Concat(new string[]
            {
                "+",
                simCarrier.CountryCode,
                text2,
                text3,
                text4
            });

            string[] source = new string[]
            {
                "Niue"
            };

            string[] source2 = new string[]
            {
                "Faroe Islands",
                "Armenia",
                "Andorra",
                "Tonga",
                "Cook Islands",
                "Kiribati"
            };

            string[] source3 = new string[]
            {
                "Guinea Bissau",
                "Greenland",
                "Sweden",
                "Saint-Pierre and Miquelon",
                "Venezuela",
                "New Caledonia",
                "French Polynesia",
                "Sri Lanka"
            };

            string[] source4 = new string[]
            {
                "Gambia",
                "Liberia",
                "Cape Verde",
                "Gabon",
                "Seychelles",
                "Madagascar",
                "Comoros",
                "Eritrea",
                "Iceland",
                "Finland",
                "Liechtenstein",
                "Denmark",
                "Norway",
                "Belize",
                "Argentina",
                "Suriname",
                "Singapore",
                "Brunei",
                "Solomon Islands",
                "Vanuatu",
                "Fiji",
                "Palau",
                "Samoa",
                "Micronesia",
                "Maldives",
                "Bhutan",
                "Turkmenistan"
            };

            string[] source5 = new string[]
            {
                "Kazakhstan",
                "Tunisia",
                "Mauritania",
                "Mali",
                "Ivory Coast",
                "Burkina Faso",
                "Niger",
                "Togo",
                "Benin",
                "Mauritius",
                "Sierra Leone",
                "Nigeria",
                "Chad",
                "Burundi",
                "Mozambique",
                "Central African Republic",
                "Djibouti",
                "Lesotho",
                "Botswana",
                "Swaziland",
                "South Africa",
                "Monaco",
                "Netherlands",
                "Belgium",
                "France",
                "Spain",
                "Gibraltar",
                "Albania",
                "Malta",
                "Cyprus",
                "Hungary",
                "Lithuania",
                "Latvia",
                "Estonia",
                "Moldova",
                "Montenegro",
                "Bosnia and Herzegovina",
                "Macedonia",
                "Romania",
                "Switzerland",
                "Poland",
                "Guatemala",
                "Honduras",
                "Nicaragua",
                "Costa Rica",
                "Panama",
                "Haiti",
                "Peru",
                "Cuba",
                "Chile",
                "Colombia",
                "Paraguay",
                "Uruguay",
                "Malaysia",
                "Australia",
                "New Zealand",
                "Thailand",
                "East Timor",
                "Papua New Guinea",
                "Viet Nam",
                "Hongkong",
                "Macao",
                "Afghanistan",
                "Lebanon",
                "Kuwait",
                "Oman",
                "Bahrain",
                "Qatar",
                "Mongolia"
            };

            string[] source6 = new string[]
            {
                "Morocco",
                "Algeria",
                "Senegal",
                "Guinea",
                "Ghana",
                "Cameroon",
                "Equatorial Guinea",
                "Republic of Congo",
                "Democratic Republic of Congo",
                "Angola",
                "Zambia",
                "Sudan",
                "Rwanda",
                "Somalia",
                "Kenya",
                "Tanzania",
                "Uganda",
                "Reunion",
                "Zimbabwe",
                "Belarus",
                "Namibia",
                "Malawi",
                "Portugal",
                "Luxembourg",
                "Ireland",
                "Bulgaria",
                "Ukraine",
                "Serbia",
                "Croatia",
                "Slovenia",
                "Czech Republic",
                "Slovakia",
                "El Salvador",
                "Bolivia",
                "Ecuador",
                "Jordan",
                "Saudi Arabia",
                "Yemen",
                "United Arab Emirates",
                "Israel",
                "Tajikistan",
                "Azerbaijan",
                "Georgia",
                "Kyrgyzstan",
                "Uzbekistan"
            };

            string[] source7 = new string[]
            {
                "China",
                "Bangladesh",
                "Taiwan",
                "Turkey"
            };

            string[] source8 = new string[0];

            string[] source9 = new string[]
            {
                "Guadeloupe"
            };

            bool flag = simCarrier != null && source.Contains(simCarrier.CountryName);
            string result;

            if (flag)
            {
                result = text.Substring(0, 8);
            }
            else
            {
                bool flag2 = simCarrier != null && source2.Contains(simCarrier.CountryName);

                if (flag2)
                {
                    result = text.Substring(0, 9);
                }
                else
                {
                    bool flag3 = simCarrier != null && source3.Contains(simCarrier.CountryName);

                    if (flag3)
                    {
                        result = text.Substring(0, 10);
                    }
                    else
                    {
                        bool flag4 = simCarrier != null && source4.Contains(simCarrier.CountryName);

                        if (flag4)
                        {
                            result = text.Substring(0, 11);
                        }
                        else
                        {
                            bool flag5 = simCarrier != null && source5.Contains(simCarrier.CountryName);

                            if (flag5)
                            {
                                result = text.Substring(0, 12);
                            }
                            else
                            {
                                bool flag6 = simCarrier != null && source6.Contains(simCarrier.CountryName);

                                if (flag6)
                                {
                                    result = text.Substring(0, 13);
                                }
                                else
                                {
                                    bool flag7 = simCarrier != null && source7.Contains(simCarrier.CountryName);

                                    if (flag7)
                                    {
                                        result = text.Substring(0, 14);
                                    }
                                    else
                                    {
                                        bool flag8 = simCarrier != null && source8.Contains(simCarrier.CountryName);

                                        if (flag8)
                                        {
                                            result = text.Substring(0, 15);
                                        }
                                        else
                                        {
                                            bool flag9 = simCarrier != null && source9.Contains(simCarrier.CountryName);

                                            if (flag9)
                                            {
                                                result = text.Substring(0, 16);
                                            }
                                            else
                                            {
                                                result = text.Substring(0, simCarrier.CountryCode.Length + 10 + 1);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return result;
        }

        public static int randomInRangeButExclude(int min, int max, int minExclude, int maxExclude)
        {
            int num = Random.Shared.Next(min, max);

            while (num <= maxExclude && num >= minExclude)
            {
                num = Random.Shared.Next(min, max);
            }

            return num;
        }

        public static string RandomImei(string begin = "")
        {
            string[] array = new string[]
            {
                "35584011",
                "35249411"
            };

            int[] array2 = new int[]
            {
                0,
                1,
                2,
                3,
                4,
                5,
                6,
                7,
                8,
                9
            };

            string text = (!string.IsNullOrEmpty(begin))
                ? begin
                : array[Random.Shared.Next(0, array.Length)];

            while (text.Length < 14)
            {
                text += array2[Random.Shared.Next(0, array2.Length)].ToString();
                Thread.Sleep(5);
            }

            return text + (string)RandomService.LuhnCheckDigit(text);
        }

        private static object LuhnCheckDigit(object str)
        {
            int num = 0;

            for (int i = 0; i < ((string)str).Length; i++)
            {
                bool flag = i % 2 == 0;

                if (flag)
                {
                    num += int.Parse(((string)str).Substring(i, 1));
                }
                else
                {
                    int num2 = int.Parse(((string)str).Substring(i, 1)) * 2;
                    num = ((num2 > 9) ? (num + (1 + num2 % 10)) : (num + num2));
                }
            }

            return ((num % 10 != 0) ? (10 - num % 10) : 0).ToString();
        }

        public static string GeneratePasswordText(
            string mode = "fullNameNumber",
            int minYear = 1990,
            int maxYear = 2005,
            int numberLength = 4)
        {
            string[] lastNames =
            {
                "nguyen", "tran", "le", "pham", "hoang", "huynh", "phan", "vu", "vo", "dang", "bui", "do"
            };

            string[] middleNames =
            {
                "van", "duc", "minh", "quang", "hoang", "gia", "thanh", "tuan", "anh", "huu"
            };

            string[] firstNames =
            {
                "an", "bao", "huy", "khang", "long", "nam", "phong", "quan", "son", "dat", "hai", "duy"
            };

            if (string.IsNullOrWhiteSpace(mode))
            {
                mode = "fullNameNumber";
            }

            if (minYear <= 0)
            {
                minYear = 1990;
            }

            if (maxYear <= 0)
            {
                maxYear = 2005;
            }

            if (maxYear < minYear)
            {
                maxYear = minYear;
            }

            if (numberLength <= 0)
            {
                numberLength = 4;
            }

            string lastName = lastNames[randomInRange(0, lastNames.Length)];
            string middleName = middleNames[randomInRange(0, middleNames.Length)];
            string firstName = firstNames[randomInRange(0, firstNames.Length)];

            int year = randomInRange(minYear, maxYear + 1);
            string number = GenerateNumberText(numberLength);

            string result = mode switch
            {
                "fullNameYear" => $"{lastName}{middleName}{firstName}{year}",
                "nameNumber" => $"{firstName}{number}",
                _ => $"{lastName}{middleName}{firstName}{number}",
            };

            return result.ToLowerInvariant();
        }

        private static string GenerateNumberText(int length)
        {
            string result = string.Empty;

            for (int i = 0; i < length; i++)
            {
                result += randomInRange(0, 10).ToString();
            }

            return result;
        }
    }
}