using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Utils
{
    public static class StringUtils
    {
        public static string NormalizeEmpty(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string normalizedValue = value.Trim();

            if (normalizedValue.Equals("null", StringComparison.OrdinalIgnoreCase) ||
                normalizedValue.Equals("undefined", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return normalizedValue;
        }

        public static string NormalizeKey(string? value)
        {
            return NormalizeEmpty(value).ToLower();
        }
    }
}
