using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Utils
{
    public static class StringUtils
    {
        public static string NormalizeEmpty(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string text = value.Trim();

            if (text.Equals("null", StringComparison.OrdinalIgnoreCase) ||
                text.Equals("undefined", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return text;
        }

        public static string NormalizeKey(string? value)
        {
            return NormalizeEmpty(value).ToLower();
        }
    }
}
