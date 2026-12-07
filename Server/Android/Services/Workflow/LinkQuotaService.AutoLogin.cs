using H2.Server.Android.Models.ProviderConfig;
using System.Globalization;
using System.Text.Json;

namespace H2.Server.Android.Services.Workflow
{
    public sealed partial class LinkQuotaService
    {
        private readonly Dictionary<string, DateTimeOffset> _loginClaims = new(StringComparer.OrdinalIgnoreCase);

        private sealed class LoginLink
        {
            public int Target { get; set; }
            public string? CodeConfigId { get; set; }
            public string Tag { get; set; } = string.Empty;
            public string AccountType { get; set; } = "all";
            public int PreparedRuns { get; set; }
            public string LastPreparedDate { get; set; } = string.Empty;
            public List<LoginAccount> Accounts { get; set; } = new();
            public List<string> FailedAccounts { get; set; } = new();
        }

        private sealed class LoginAccount
        {
            public string Account { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public DateTimeOffset CreatedAt { get; set; }
            public DateTimeOffset? CompletedAt { get; set; }
        }

        private string LoginFilePath(string date) => Path.Combine(_directoryPath, date, "login.json");
        private static string LoginClaimKey(string date, string code, string account) =>
            $"{date}\u001f{code}\u001f{account}";

        private async Task<Dictionary<string, LoginLink>> ReadLoginAsync(string date)
        {
            string path = LoginFilePath(date);
            if (!File.Exists(path)) return new(StringComparer.OrdinalIgnoreCase);
            await using FileStream stream = File.OpenRead(path);
            Dictionary<string, LoginLink> data = await JsonSerializer.DeserializeAsync<Dictionary<string, LoginLink>>(
                stream, JsonOptions) ?? new();
            return new(data, StringComparer.OrdinalIgnoreCase);
        }

        private async Task WriteLoginAsync(string date, Dictionary<string, LoginLink> data)
        {
            string path = LoginFilePath(date);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporaryPath = path + ".tmp";
            await using (FileStream stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, data, JsonOptions);
            File.Move(temporaryPath, path, true);
        }

        private static void ValidateLoginDate(string date)
        {
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
                throw new ArgumentException("Ngày Login phải có định dạng yyyy-MM-dd");
        }

        public async Task<DailyStatistics> PrepareLoginStatisticsAsync(string date, CodeSetConfig codeSet,
            IReadOnlyDictionary<string, string>? accountTypes = null)
        {
            ValidateLoginDate(date);
            await _lock.WaitAsync();
            try
            {
                Dictionary<string, LoginLink> login = await ReadLoginAsync(date);
                LinkProgressFile reg = await ReadAsync(date);
                foreach (CodeSetItem code in codeSet.Codes.Where(item => item.Enabled &&
                    !string.IsNullOrWhiteSpace(item.Value)))
                {
                    string url = code.Value.Trim();
                    if (!login.TryGetValue(url, out LoginLink? link))
                    {
                        int minimum = Math.Max(0, code.QuotaMin ?? code.Quota);
                        int maximum = Math.Max(minimum, code.QuotaMax ?? code.Quota);
                        link = new LoginLink
                        {
                            Target = Random.Shared.Next(minimum, maximum + 1),
                            CodeConfigId = codeSet.Id,
                            Tag = code.Tag,
                            AccountType = accountTypes != null && accountTypes.TryGetValue(url, out string? type)
                                ? type : "all"
                        };
                        login[url] = link;
                    }
                    link.CodeConfigId = codeSet.Id;
                    if (accountTypes != null && accountTypes.TryGetValue(url, out string? currentType))
                        link.AccountType = currentType;
                    if (!reg.TryGetValue(url, out LinkProgress? source)) continue;
                    string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    bool rotate = link.Accounts.Count > 0 &&
                        date != today && link.LastPreparedDate != today;
                    if (rotate)
                    {
                        List<LoginAccount> previous = link.Accounts.ToList();
                        int keepCount = (previous.Count + 1) / 2;
                        List<LoginAccount> retained = previous.OrderBy(_ => Random.Shared.Next())
                            .Take(keepCount)
                            .Select(item => new LoginAccount
                            {
                                Account = item.Account, Password = item.Password,
                                CreatedAt = item.CreatedAt
                            }).ToList();
                        string type = link.AccountType;
                        List<SavedDataRecord> sourceCandidates = source.SavedData
                            .Where(item => !string.IsNullOrWhiteSpace(item.Account) &&
                                (type == "gmail" ? item.Account.Contains('@') :
                                    type == "phone" ? !item.Account.Contains('@') : true))
                            .GroupBy(item => item.Account, StringComparer.OrdinalIgnoreCase)
                            .Select(group => group.OrderByDescending(item => item.CreatedAt).First())
                            .Where(item => !retained.Any(old => old.Account.Equals(item.Account,
                                StringComparison.OrdinalIgnoreCase)) &&
                                !link.FailedAccounts.Contains(item.Account, StringComparer.OrdinalIgnoreCase))
                            .OrderBy(_ => Random.Shared.Next())
                            .ToList();
                        List<LoginAccount> replacements = sourceCandidates
                            .Take(Math.Max(0, link.Target - retained.Count))
                            .Select(item => new LoginAccount
                            {
                                Account = item.Account, Password = item.Password,
                                CreatedAt = item.CreatedAt
                            }).ToList();
                        link.Accounts = retained.Concat(replacements).ToList();
                    }
                    HashSet<string> existing = link.Accounts.Select(item => item.Account)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    string accountType = link.AccountType;
                    List<SavedDataRecord> eligible = source.SavedData
                        .Where(item => !string.IsNullOrWhiteSpace(item.Account) &&
                            (accountType == "gmail" ? item.Account.Contains('@') :
                                accountType == "phone" ? !item.Account.Contains('@') : true))
                        .GroupBy(item => item.Account, StringComparer.OrdinalIgnoreCase)
                        .Select(group => group.OrderByDescending(item => item.CreatedAt).First())
                        .Where(item => !existing.Contains(item.Account) &&
                            !link.FailedAccounts.Contains(item.Account, StringComparer.OrdinalIgnoreCase))
                        .OrderBy(_ => Random.Shared.Next())
                        .ToList();
                    bool mayFillTarget = link.PreparedRuns == 0 ||
                        date == DateTime.Now.ToString("yyyy-MM-dd");
                    int batchSize = mayFillTarget
                        ? Math.Max(0, link.Target - link.Accounts.Count)
                        : 0;
                    foreach (SavedDataRecord record in eligible.Take(batchSize))
                        link.Accounts.Add(new LoginAccount
                        {
                            Account = record.Account, Password = record.Password, CreatedAt = record.CreatedAt
                        });
                    link.Target = Math.Max(link.Target, link.Accounts.Count);
                    link.PreparedRuns++;
                    link.LastPreparedDate = today;
                }
                await WriteLoginAsync(date, login);
                return BuildLoginStatistics(date, login);
            }
            finally { _lock.Release(); }
        }

        public async Task<DailyStatistics> GetLoginStatisticsAsync(string date)
        {
            ValidateLoginDate(date);
            await _lock.WaitAsync();
            try { return BuildLoginStatistics(date, await ReadLoginAsync(date)); }
            finally { _lock.Release(); }
        }

        private DailyStatistics BuildLoginStatistics(string date, Dictionary<string, LoginLink> data)
        {
            List<LinkStatistics> links = data.Select(pair =>
            {
                int completed = pair.Value.Accounts.Count(item => item.CompletedAt != null);
                int reserved = pair.Value.Accounts.Count(item =>
                    _loginClaims.ContainsKey(LoginClaimKey(date, pair.Key, item.Account)));
                List<SavedDataStatistics> accounts = pair.Value.Accounts.Select(item =>
                    new SavedDataStatistics(string.Empty, item.Account, item.Password, string.Empty,
                        "auto", item.CreatedAt, 0, new Dictionary<string, int>())
                    {
                        LoginStatus = item.CompletedAt != null ? "completed" :
                            _loginClaims.ContainsKey(LoginClaimKey(date, pair.Key, item.Account)) ? "running" : "pending",
                        LoginRunAt = item.CompletedAt ??
                            (_loginClaims.TryGetValue(LoginClaimKey(date, pair.Key, item.Account), out DateTimeOffset startedAt)
                                ? startedAt : null)
                    }).ToList();
                return new LinkStatistics(pair.Key, pair.Value.Target, completed, reserved,
                    Math.Max(0, pair.Value.Target - completed - reserved), accounts)
                { Tag = pair.Value.Tag, CodeConfigId = pair.Value.CodeConfigId };
            }).ToList();
            return new DailyStatistics(date, "login", links.Count, links.Sum(item => item.Target),
                links.Sum(item => item.Completed), links.Sum(item => item.Reserved),
                links.Sum(item => item.Remaining), links);
        }

        public async Task<DailyStatistics> UpdateLoginTargetAsync(string date, string url, int target)
        {
            ValidateLoginDate(date);
            if (target < 0) throw new ArgumentException("Mục tiêu không được âm");
            await _lock.WaitAsync();
            try
            {
                Dictionary<string, LoginLink> login = await ReadLoginAsync(date);
                if (!login.TryGetValue(url, out LoginLink? link))
                    throw new ArgumentException("Không tìm thấy Link AUTO LOGIN");
                int protectedCount = link.Accounts.Count(item => item.CompletedAt != null ||
                    _loginClaims.ContainsKey(LoginClaimKey(date, url, item.Account)));
                if (target < protectedCount)
                    throw new ArgumentException("Không thể giảm dưới số tài khoản đã chạy hoặc đang chạy");
                link.Target = target;
                if (link.Accounts.Count > target)
                {
                    int removeCount = link.Accounts.Count - target;
                    link.Accounts.RemoveAll(item => item.CompletedAt == null &&
                        !_loginClaims.ContainsKey(LoginClaimKey(date, url, item.Account)) && removeCount-- > 0);
                }
                LinkProgressFile reg = await ReadAsync(date);
                if (reg.TryGetValue(url, out LinkProgress? source))
                {
                    HashSet<string> existing = link.Accounts.Select(item => item.Account)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    foreach (SavedDataRecord record in source.SavedData
                        .Where(item => !string.IsNullOrWhiteSpace(item.Account) &&
                            (link.AccountType == "gmail" ? item.Account.Contains('@') :
                                link.AccountType == "phone" ? !item.Account.Contains('@') : true))
                        .GroupBy(item => item.Account, StringComparer.OrdinalIgnoreCase)
                        .Select(group => group.OrderByDescending(item => item.CreatedAt).First())
                        .Where(item => !existing.Contains(item.Account) &&
                            !link.FailedAccounts.Contains(item.Account, StringComparer.OrdinalIgnoreCase))
                        .OrderBy(_ => Random.Shared.Next())
                        .Take(Math.Max(0, target - link.Accounts.Count)))
                        link.Accounts.Add(new LoginAccount
                        { Account = record.Account, Password = record.Password, CreatedAt = record.CreatedAt });
                }
                await WriteLoginAsync(date, login);
                return BuildLoginStatistics(date, login);
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> TryClaimLoginAsync(string date, string code, string account)
        {
            await _lock.WaitAsync();
            try
            {
                Dictionary<string, LoginLink> data = await ReadLoginAsync(date);
                if (!data.TryGetValue(code, out LoginLink? link) ||
                    !link.Accounts.Any(item => item.Account.Equals(account, StringComparison.OrdinalIgnoreCase) &&
                        item.CompletedAt == null)) return false;
                return _loginClaims.TryAdd(LoginClaimKey(date, code, account), DateTimeOffset.Now);
            }
            finally { _lock.Release(); }
        }

        public async Task FinishLoginAsync(string date, string code, string account, bool succeeded,
            bool canceled = false)
        {
            await _lock.WaitAsync();
            try
            {
                _loginClaims.Remove(LoginClaimKey(date, code, account));
                if (canceled) return;
                Dictionary<string, LoginLink> data = await ReadLoginAsync(date);
                LoginLink? link = data.GetValueOrDefault(code);
                LoginAccount? item = link?.Accounts.FirstOrDefault(value =>
                    value.Account.Equals(account, StringComparison.OrdinalIgnoreCase));
                if (item == null) return;
                if (succeeded)
                {
                    item.CompletedAt ??= DateTimeOffset.Now;
                }
                else
                {
                    link!.Accounts.Remove(item);
                    if (!link.FailedAccounts.Contains(account, StringComparer.OrdinalIgnoreCase))
                        link.FailedAccounts.Add(account);
                    LinkProgressFile sourceData = await ReadAsync(date);
                    if (sourceData.TryGetValue(code, out LinkProgress? source))
                    {
                        HashSet<string> excluded = link.Accounts.Select(value => value.Account)
                            .Concat(link.FailedAccounts).ToHashSet(StringComparer.OrdinalIgnoreCase);
                        SavedDataRecord? replacement = source.SavedData
                            .Where(value => !string.IsNullOrWhiteSpace(value.Account) &&
                                (link.AccountType == "gmail" ? value.Account.Contains('@') :
                                    link.AccountType == "phone" ? !value.Account.Contains('@') : true) &&
                                !excluded.Contains(value.Account))
                            .OrderBy(_ => Random.Shared.Next())
                            .FirstOrDefault();
                        if (replacement != null)
                            link.Accounts.Add(new LoginAccount
                            {
                                Account = replacement.Account,
                                Password = replacement.Password,
                                CreatedAt = replacement.CreatedAt
                            });
                    }
                }
                await WriteLoginAsync(date, data);
            }
            finally { _lock.Release(); }
        }
    }
}
