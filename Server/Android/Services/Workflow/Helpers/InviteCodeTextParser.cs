using System.Text.RegularExpressions;

namespace H2.Server.Android.Services.Workflow.Helpers
{
    internal static class InviteCodeTextParser
    {
        private static readonly Regex InviteCodePattern = new(
            @"^\s*M\u00E3\s+m\u1EDDi\s*[:\uFF1A]\s*(?<code>\S+)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1)
        );

        public static string? Extract(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            Match match = InviteCodePattern.Match(text);
            return match.Success ? match.Groups["code"].Value : null;
        }

    }
}
