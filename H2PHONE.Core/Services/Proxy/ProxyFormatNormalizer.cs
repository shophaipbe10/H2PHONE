using System.Text;
using System.Text.RegularExpressions;

namespace H2PHONE.Core.Services.Proxy;

internal static class ProxyFormatNormalizer
{
    private static readonly string[] Fields = ["host", "port", "username", "password"];
    private static readonly Regex FieldPattern = new(@"\{(host|port|username|password)\}", RegexOptions.Compiled);

    public static string Normalize(string value, string format)
    {
        string input = value.Trim();
        // Keep saved templates that used {ip} working.
        string normalizedFormat = format.Replace("{ip}", "{host}");
        string template = normalizedFormat.Contains('{') ? normalizedFormat
            : normalizedFormat.Replace("ip", "host").Replace("host", "{host}")
                .Replace("port", "{port}").Replace("username", "{username}")
                .Replace("password", "{password}");
        var tokens = FieldPattern.Matches(template);
        if (tokens.Count != 4 || Fields.Any(field => tokens.Count(match => match.Groups[1].Value == field) != 1))
            throw new InvalidOperationException("Mẫu proxy phải có đúng {host}, {port}, {username}, {password}");

        var pattern = new StringBuilder("^");
        int previous = 0;
        foreach (Match token in tokens)
        {
            pattern.Append(Regex.Escape(template[previous..token.Index]));
            pattern.Append("(?<").Append(token.Groups[1].Value).Append(@">.+?)");
            previous = token.Index + token.Length;
        }
        pattern.Append(Regex.Escape(template[previous..])).Append('$');
        var matchResult = Regex.Match(input, pattern.ToString(), RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));
        if (!matchResult.Success || !int.TryParse(matchResult.Groups["port"].Value, out int port) ||
            port is < 1 or > 65535)
            throw new InvalidOperationException("Proxy trả về không khớp định dạng đã chọn");
        return $"{matchResult.Groups["host"].Value}:{port}:{matchResult.Groups["username"].Value}:{matchResult.Groups["password"].Value}";
    }
}
