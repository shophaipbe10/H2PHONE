using H2.Server.Android.Models.Workflow;
using H2.Server.Android.Models.ProviderConfig;
using System.Globalization;
using System.Text.Json;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.Workflow
{
    public sealed partial class LinkQuotaService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        private readonly SemaphoreSlim _lock = new(1, 1);
        private readonly Dictionary<string, Reservation> _reservations = new();
        private readonly Dictionary<string, string> _lastRandomUrlByScope = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _completionNotifications = new(StringComparer.OrdinalIgnoreCase);
        private readonly string _directoryPath;

        public LinkQuotaService()
            : this(AppStoragePathService.Default)
        {
        }

        public LinkQuotaService(AppStoragePathService storagePathService)
        {
            _directoryPath = storagePathService.GetDirectoryPath("LinkQuota");
        }

        public async Task SyncNewConfiguredCodesAsync(IReadOnlyCollection<CodeSetConfig> codeSets)
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile regProgress = await ReadAsync(date);
                LinkProgressFile noRegProgress = await ReadNoRegAsync(date);
                foreach (LinkProgressFile progress in new[] { regProgress, noRegProgress })
                {
                    foreach (CodeSetConfig codeSet in codeSets)
                    {
                        List<CodeSetItem> codes = codeSet.Codes
                            .Where(code => code.Enabled && !string.IsNullOrWhiteSpace(code.Value))
                            .ToList();
                        if (!codes.Any(code => progress.ContainsKey(code.Value.Trim()))) continue;
                        int order = progress.Count;
                        foreach (CodeSetItem code in codes)
                        {
                            string url = code.Value.Trim();
                            if (progress.ContainsKey(url)) continue;
                            (int minimum, int maximum) = ResolveTargetRange(new QuotaLinkItem
                            {
                                Url = url, Target = code.Quota,
                                MinTarget = code.QuotaMin, MaxTarget = code.QuotaMax
                            });
                            progress[url] = new LinkProgress
                            {
                                Target = Random.Shared.Next(minimum, maximum + 1),
                                DisplayOrder = order++
                            };
                        }
                    }
                }
                await WriteAsync(date, regProgress);
                await WriteNoRegAsync(date, noRegProgress);
            }
            finally { _lock.Release(); }
        }

        public async Task<Reservation?> ReserveAsync(IReadOnlyCollection<QuotaLinkItem> configuredLinks, string mode)
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile progress = await ReadAsync(date);
                List<(string Url, int Remaining, int NextSequence, int Completed, int Target)> available = new();

                int configuredOrder = 0;
                foreach (QuotaLinkItem configured in configuredLinks)
                {
                    string url = configured.Url?.Trim() ?? string.Empty;
                    (int minimumTarget, int maximumTarget) = ResolveTargetRange(configured);
                    if (string.IsNullOrWhiteSpace(url) || maximumTarget <= 0) continue;
                    if (!progress.TryGetValue(url, out LinkProgress? link))
                    {
                        link = new LinkProgress();
                        progress[url] = link;
                    }
                    link.DisplayOrder = configuredOrder++;
                    if (link.Target <= 0 && !link.TargetOverridden)
                    {
                        link.Target = Random.Shared.Next(minimumTarget, maximumTarget + 1);
                    }
                    int reserved = _reservations.Values.Count(item => item.Date == date && item.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
                    int completedCount = GetCompletedCount(link);
                    int remaining = link.Target - completedCount - reserved;
                    int completed = completedCount + reserved;
                    if (remaining > 0) available.Add((url, remaining, completed + 1, completed, link.Target));
                }

                await WriteAsync(date, progress);
                int totalRemaining = available.Sum(item => item.Remaining);
                if (totalRemaining <= 0) return null;

                (string Url, int Remaining, int NextSequence, int Completed, int Target) selected = available[0];
                if (!mode.Equals("sequential", StringComparison.OrdinalIgnoreCase))
                {
                    string randomScope = BuildRandomScope(date, configuredLinks);
                    List<(string Url, int Remaining, int NextSequence, int Completed, int Target)> randomCandidates = available;
                    if (
                        available.Count > 1 &&
                        _lastRandomUrlByScope.TryGetValue(randomScope, out string? lastUrl)
                    )
                    {
                        randomCandidates = available
                            .Where(item => !item.Url.Equals(lastUrl, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                    }

                    (string Url, int Remaining, int NextSequence, int Completed, int Target) leastComplete =
                        randomCandidates.Aggregate((best, item) =>
                            (long)item.Completed * best.Target < (long)best.Completed * item.Target
                                ? item
                                : best);
                    List<(string Url, int Remaining, int NextSequence, int Completed, int Target)> balancedCandidates =
                        randomCandidates.Where(item =>
                            (long)item.Completed * leastComplete.Target ==
                            (long)leastComplete.Completed * item.Target).ToList();
                    selected = balancedCandidates[Random.Shared.Next(balancedCandidates.Count)];
                    _lastRandomUrlByScope[randomScope] = selected.Url;
                }

                Reservation reservation = new(
                    Guid.NewGuid().ToString("N"),
                    date,
                    selected.Url,
                    selected.NextSequence,
                    selected.Target,
                    "reg",
                    selected.NextSequence
                );
                _reservations[reservation.Token] = reservation;
                return reservation;
            }
            finally { _lock.Release(); }
        }

        public async Task<int> CommitAsync(
            string token,
            string data,
            string deviceId,
            string account,
            string password,
            bool skipDuplicateCheck = false
        )
        {
            await _lock.WaitAsync();
            try
            {
                if (!_reservations.Remove(token, out Reservation? reservation))
                    throw new Exception("Không tìm thấy lượt giữ quota cho thiết bị");
                if (reservation.RunType == "no_reg")
                    throw new Exception("Lượt No Reg không được lưu tài khoản");
                LinkProgressFile progress = await ReadAsync(reservation.Date);
                if (!skipDuplicateCheck && progress.Values.SelectMany(link => link.SavedData).Any(item => item.Data.Equals(data, StringComparison.OrdinalIgnoreCase)))
                    throw new Exception($"Dữ liệu đã tồn tại trong file tiến độ: {data}");
                if (!progress.TryGetValue(reservation.Url, out LinkProgress? link))
                    throw new Exception($"Không tìm thấy link trong file tiến độ: {reservation.Url}");

                link.SavedData.Add(new SavedDataRecord
                {
                    Data = data,
                    Account = account,
                    Password = password,
                    DeviceId = deviceId,
                    SaveMode = "auto",
                    CreatedAt = DateTimeOffset.Now
                });
                await WriteAsync(reservation.Date, progress);
                return GetCompletedCount(link);
            }
            finally { _lock.Release(); }
        }

        public async Task<Reservation?> ReserveScheduledAsync(
            ScheduledQuotaPlan defaultPlan,
            IReadOnlyDictionary<int, ScheduledQuotaPlan> plansByPosition,
            int cycleLength,
            string mode,
            IReadOnlyDictionary<(int Position, string Url), ScheduledQuotaPlan>? codePlans = null
        )
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile regProgress = await ReadAsync(date);
                LinkProgressFile noRegProgress = await ReadNoRegAsync(date);
                List<ScheduledQuotaPlan> plans = plansByPosition.Values.Append(defaultPlan)
                    .Concat(codePlans?.Values ?? Enumerable.Empty<ScheduledQuotaPlan>()).ToList();

                HashSet<(string RunType, string Url)> configuredKeys = plans
                    .SelectMany(plan => plan.ConfiguredLinks.Select(link => (
                        RunType: NormalizeRunType(plan.RunType),
                        Url: link.Url?.Trim() ?? string.Empty
                    )))
                    .Where(item => !string.IsNullOrWhiteSpace(item.Url))
                    .ToHashSet();
                int completed = configuredKeys.Sum(item =>
                    {
                        LinkProgressFile progress = item.RunType == "no_reg" ? noRegProgress : regProgress;
                        return progress.TryGetValue(item.Url, out LinkProgress? link)
                            ? GetCompletedCount(link)
                            : 0;
                    });
                int reserved = _reservations.Values.Count(item =>
                    item.Date == date && configuredKeys.Contains((item.RunType, item.Url)));
                int sequence = completed + reserved + 1;
                List<(string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType)> available = new();

                int configuredOrder = 0;
                foreach (QuotaLinkItem defaultLink in defaultPlan.ConfiguredLinks)
                {
                    string url = defaultLink.Url?.Trim() ?? string.Empty;

                    int linkCompletedAcrossTypes =
                        (regProgress.TryGetValue(url, out LinkProgress? regLink) ? GetCompletedCount(regLink) : 0) +
                        (noRegProgress.TryGetValue(url, out LinkProgress? noRegLink) ? GetCompletedCount(noRegLink) : 0);
                    int linkReservedAcrossTypes = _reservations.Values.Count(item =>
                        item.Date == date && item.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
                    int linkSequence = linkCompletedAcrossTypes + linkReservedAcrossTypes + 1;
                    int position = ((linkSequence - 1) % Math.Max(1, cycleLength)) + 1;
                    ScheduledQuotaPlan selectedPlan = plansByPosition.TryGetValue(position, out ScheduledQuotaPlan? matched)
                        ? matched
                        : defaultPlan;
                    if (codePlans != null && codePlans.TryGetValue((position, url.ToUpperInvariant()), out ScheduledQuotaPlan? codePlan))
                        selectedPlan = codePlan;
                    QuotaLinkItem? configured = selectedPlan.ConfiguredLinks.FirstOrDefault(item =>
                        string.Equals(item.Url?.Trim(), url, StringComparison.OrdinalIgnoreCase));
                    if (configured == null) continue;
                    (int minimumTarget, int maximumTarget) = ResolveTargetRange(configured);
                    if (string.IsNullOrWhiteSpace(url) || maximumTarget <= 0) continue;
                    string runType = NormalizeRunType(selectedPlan.RunType);
                    LinkProgressFile selectedProgress = runType == "no_reg" ? noRegProgress : regProgress;
                    if (!selectedProgress.TryGetValue(url, out LinkProgress? link))
                    {
                        link = new LinkProgress();
                        selectedProgress[url] = link;
                    }
                    link.CodeConfigId = selectedPlan.CodeConfigId;
                    link.DisplayOrder = configuredOrder++;
                    if (link.Target <= 0 && !link.TargetOverridden)
                        link.Target = Random.Shared.Next(minimumTarget, maximumTarget + 1);

                    int linkReserved = _reservations.Values.Count(item =>
                        item.Date == date &&
                        item.RunType == runType &&
                        item.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
                    int linkCompleted = GetCompletedCount(link);
                    int remaining = link.Target - linkCompleted - linkReserved;
                    if (remaining > 0)
                        available.Add((url, remaining, linkCompleted + linkReserved, link.Target, linkSequence, runType));
                }

                await WriteAsync(date, regProgress);
                await WriteNoRegAsync(date, noRegProgress);
                if (available.Count == 0) return null;

                string randomScope = $"scheduled:{BuildRandomScope(date, defaultPlan.ConfiguredLinks)}";
                (string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType) selected =
                    SelectScheduledCandidate(available, mode, randomScope);

                Reservation reservation = new(
                    Guid.NewGuid().ToString("N"),
                    date,
                    selected.Url,
                    sequence,
                    selected.Target,
                    selected.RunType,
                    selected.LinkSequence
                );
                _reservations[reservation.Token] = reservation;
                return reservation;
            }
            finally { _lock.Release(); }
        }

        public async Task<IReadOnlyList<string>> BuildLoginLinkScheduleAsync(
            IReadOnlyList<LoginLinkProgress> links, string mode, string sourceDate)
        {
            await _lock.WaitAsync();
            try
            {
                List<string> schedule = new();
                int[] completed = new int[links.Count];
                string scope = $"login:{sourceDate}:" + string.Join("|", links.Select(link => link.Url)
                    .OrderBy(url => url, StringComparer.OrdinalIgnoreCase));
                while (true)
                {
                    List<(string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType)> available =
                        links.Select((link, index) => (link.Url, Remaining: link.Count - completed[index],
                            Completed: completed[index], Target: link.Count, LinkSequence: completed[index] + 1,
                            RunType: "login"))
                        .Where(item => item.Remaining > 0)
                        .ToList();
                    if (available.Count == 0) return schedule;
                    var selected = SelectScheduledCandidate(available, mode, scope);
                    schedule.Add(selected.Url);
                    int selectedIndex = -1;
                    for (int index = 0; index < links.Count; index++)
                        if (string.Equals(links[index].Url, selected.Url, StringComparison.OrdinalIgnoreCase))
                        { selectedIndex = index; break; }
                    completed[selectedIndex]++;
                }
            }
            finally { _lock.Release(); }
        }

        private (string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType)
            SelectScheduledCandidate(
                List<(string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType)> available,
                string mode, string randomScope)
        {
            if (mode.Equals("sequential", StringComparison.OrdinalIgnoreCase)) return available[0];
            List<(string Url, int Remaining, int Completed, int Target, int LinkSequence, string RunType)> candidates = available;
            if (available.Count > 1 && _lastRandomUrlByScope.TryGetValue(randomScope, out string? lastUrl))
                candidates = available.Where(item => !item.Url.Equals(lastUrl, StringComparison.OrdinalIgnoreCase)).ToList();
            var leastComplete = candidates.Aggregate((best, item) =>
                (long)item.Completed * best.Target < (long)best.Completed * item.Target ? item : best);
            var balanced = candidates.Where(item =>
                (long)item.Completed * leastComplete.Target == (long)leastComplete.Completed * item.Target).ToList();
            var selected = balanced[Random.Shared.Next(balanced.Count)];
            _lastRandomUrlByScope[randomScope] = selected.Url;
            return selected;
        }

        public sealed record LoginLinkProgress(string Url, int Count);

        public async Task<string> CommitStandaloneAsync(
            string code,
            string data,
            string deviceId,
            string account,
            string password,
            bool skipDuplicateCheck = false
        )
        {
            string normalizedCode = code.Trim();
            if (string.IsNullOrWhiteSpace(normalizedCode))
                throw new Exception("Thiếu code để lưu dữ liệu chạy độc lập");

            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile progress = await ReadAsync(date);

                if (!skipDuplicateCheck && progress.Values.SelectMany(link => link.SavedData).Any(item =>
                    item.Data.Equals(data, StringComparison.OrdinalIgnoreCase)))
                    throw new Exception($"Dữ liệu đã tồn tại trong file tiến độ: {data}");

                if (!progress.TryGetValue(normalizedCode, out LinkProgress? link))
                {
                    link = new LinkProgress();
                    progress[normalizedCode] = link;
                }

                link.SavedData.Add(new SavedDataRecord
                {
                    Data = data,
                    Account = account,
                    Password = password,
                    DeviceId = deviceId,
                    SaveMode = "manual",
                    CreatedAt = DateTimeOffset.Now
                });
                if (link.SavedData.All(record => record.SaveMode == "manual"))
                    link.Target = GetCompletedCount(link);

                await WriteAsync(date, progress);
                return date;
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> IncrementActivityAsync(string account, string? sourceDate, string? code)
        {
            if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(sourceDate) ||
                string.IsNullOrWhiteSpace(code)) return false;

            await _lock.WaitAsync();
            try
            {
                string date = sourceDate.Trim();
                LinkProgressFile progress = await ReadAsync(date);
                SavedDataRecord? record = progress
                    .Where(link => link.Key.Equals(code.Trim(), StringComparison.OrdinalIgnoreCase))
                    .Select(link => link.Value)
                    .SelectMany(link => link.SavedData)
                    .Where(item => item.Account.Equals(account.Trim(), StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(item => item.CreatedAt)
                    .FirstOrDefault();
                if (record == null) return false;

                record.ActivityCount++;
                record.ActivityDates ??= new Dictionary<string, int>();
                string activityDate = DateTime.Now.ToString("yyyy-MM-dd");
                record.ActivityDates[activityDate] = record.ActivityDates.GetValueOrDefault(activityDate) + 1;
                await WriteAsync(date, progress);
                return true;
            }
            finally { _lock.Release(); }
        }

        public async Task ReleaseAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) return;
            await _lock.WaitAsync();
            try { _reservations.Remove(token); }
            finally { _lock.Release(); }
        }

        public async Task<Reservation> SwitchReservationToDefaultAsync(
            string token,
            ScheduledQuotaPlan defaultPlan
        )
        {
            await _lock.WaitAsync();
            try
            {
                if (!_reservations.TryGetValue(token, out Reservation? reservation))
                    throw new Exception("Không tìm thấy lượt giữ quota để chuyển sang flow mặc định");

                QuotaLinkItem? configured = defaultPlan.ConfiguredLinks.FirstOrDefault(item =>
                    string.Equals(item.Url?.Trim(), reservation.Url, StringComparison.OrdinalIgnoreCase));
                if (configured == null)
                    throw new Exception($"Flow mặc định không có link {reservation.Url}");

                string runType = NormalizeRunType(defaultPlan.RunType);
                LinkProgressFile progress = runType == "no_reg"
                    ? await ReadNoRegAsync(reservation.Date)
                    : await ReadAsync(reservation.Date);
                if (!progress.TryGetValue(reservation.Url, out LinkProgress? link))
                {
                    link = new LinkProgress();
                    progress[reservation.Url] = link;
                }
                if (link.Target <= 0 && !link.TargetOverridden)
                {
                    (int minimum, int maximum) = ResolveTargetRange(configured);
                    link.Target = Random.Shared.Next(minimum, maximum + 1);
                }

                int otherReservations = _reservations.Values.Count(item =>
                    item.Token != token && item.Date == reservation.Date && item.RunType == runType &&
                    item.Url.Equals(reservation.Url, StringComparison.OrdinalIgnoreCase));
                if (GetCompletedCount(link) + otherReservations >= link.Target)
                    throw new Exception($"Flow mặc định đã hết quota cho link {reservation.Url}");

                if (runType == "no_reg") await WriteNoRegAsync(reservation.Date, progress);
                else await WriteAsync(reservation.Date, progress);

                Reservation switched = reservation with { RunType = runType, Target = link.Target };
                _reservations[token] = switched;
                return switched;
            }
            finally { _lock.Release(); }
        }

        public async Task<int> CompleteCycleAsync(string token)
        {
            await _lock.WaitAsync();
            try
            {
                if (!_reservations.Remove(token, out Reservation? reservation))
                    throw new Exception("Không tìm thấy lượt giữ quota cho thiết bị");
                LinkProgressFile progress = reservation.RunType == "no_reg"
                    ? await ReadNoRegAsync(reservation.Date)
                    : await ReadAsync(reservation.Date);
                if (!progress.TryGetValue(reservation.Url, out LinkProgress? link))
                    throw new Exception($"Không tìm thấy link trong file tiến độ: {reservation.Url}");

                link.CompletedCycles++;
                if (reservation.RunType == "no_reg") await WriteNoRegAsync(reservation.Date, progress);
                else await WriteAsync(reservation.Date, progress);
                return GetCompletedCount(link);
            }
            finally { _lock.Release(); }
        }

        public async Task<List<ProgressSnapshot>> GetProgressAsync(
            IReadOnlyCollection<QuotaLinkItem> configuredLinks,
            string runType = "reg"
        )
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile progress = NormalizeRunType(runType) == "no_reg"
                    ? await ReadNoRegAsync(date)
                    : await ReadAsync(date);

                return configuredLinks
                    .Where(item => !string.IsNullOrWhiteSpace(item.Url))
                    .GroupBy(
                        item => item.Url!.Trim(),
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Select(group =>
                    {
                        QuotaLinkItem configured = group.First();
                        progress.TryGetValue(group.Key, out LinkProgress? link);
                        return new ProgressSnapshot(
                            group.Key,
                            link == null ? 0 : GetCompletedCount(link),
                            link?.Target ?? configured.Target,
                            link?.SavedData.Where(record => !IsLegacyCycleRecord(record))
                                .Sum(record => record.ActivityCount) ?? 0
                        );
                    })
                    .ToList();
            }
            finally { _lock.Release(); }
        }

        public async Task<CompletionNotificationClaim?> TryClaimCompletionNotificationAsync(
            ScheduledQuotaPlan defaultPlan,
            IReadOnlyDictionary<int, ScheduledQuotaPlan> plansByPosition
        )
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile regProgress = await ReadAsync(date);
                LinkProgressFile noRegProgress = await ReadNoRegAsync(date);
                Dictionary<string, (string RunType, string Url)> configuredLinks = new(StringComparer.OrdinalIgnoreCase);

                foreach (ScheduledQuotaPlan plan in new[] { defaultPlan }.Concat(
                    plansByPosition.OrderBy(item => item.Key).Select(item => item.Value)))
                {
                    string runType = NormalizeRunType(plan.RunType);
                    foreach (QuotaLinkItem configuredLink in plan.ConfiguredLinks)
                    {
                        string url = configuredLink.Url?.Trim() ?? string.Empty;
                        if (string.IsNullOrWhiteSpace(url)) continue;
                        configuredLinks[$"{runType}:{url}"] = (runType, url);
                    }
                }

                if (configuredLinks.Count == 0) return null;

                List<CompletionProgressSnapshot> progressSnapshots = new();
                foreach ((string runType, string url) in configuredLinks.Values)
                {
                    LinkProgressFile progress = runType == "no_reg" ? noRegProgress : regProgress;
                    if (!progress.TryGetValue(url, out LinkProgress? link) || link.Target <= 0)
                        return null;

                    int completed = GetCompletedCount(link);
                    if (completed < link.Target) return null;
                    progressSnapshots.Add(new CompletionProgressSnapshot(runType, url, completed, link.Target));
                }

                string notificationScope = $"{date}:" + string.Join(
                    "|",
                    configuredLinks.Keys.OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                );
                if (!_completionNotifications.Add(notificationScope)) return null;

                return new CompletionNotificationClaim(notificationScope, progressSnapshots);
            }
            finally { _lock.Release(); }
        }

        public async Task ReleaseCompletionNotificationClaimAsync(string token)
        {
            await _lock.WaitAsync();
            try { _completionNotifications.Remove(token); }
            finally { _lock.Release(); }
        }

        public async Task<DailyStatistics> GetDailyStatisticsAsync(
            string? requestedDate = null,
            string? requestedMode = null,
            string? requestedRunType = null
        )
        {
            string date = string.IsNullOrWhiteSpace(requestedDate)
                ? DateTime.Now.ToString("yyyy-MM-dd")
                : requestedDate.Trim();

            if (!DateTime.TryParseExact(
                date,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _
            ))
                throw new ArgumentException("Ngày phải có định dạng yyyy-MM-dd");

            string mode = requestedMode?.Trim().ToLowerInvariant() ?? "all";
            if (mode is not ("all" or "auto" or "manual"))
                throw new ArgumentException("Chế độ thống kê phải là all, auto hoặc manual");
            string runType = NormalizeRunType(requestedRunType);

            await _lock.WaitAsync();
            try
            {
                LinkProgressFile progress = runType == "no_reg"
                    ? await ReadNoRegAsync(date)
                    : await ReadAsync(date);

                List<LinkStatistics> links = progress
                    .Where(item =>
                        runType == "no_reg" ||
                        mode == "all" ||
                        item.Value.SavedData.Any(record => record.SaveMode == mode)
                    )
                    .Select(item =>
                    {
                        int reserved = _reservations.Values.Count(reservation =>
                            reservation.Date == date &&
                            reservation.RunType == runType &&
                            reservation.Url.Equals(item.Key, StringComparison.OrdinalIgnoreCase)
                        );
                        List<SavedDataStatistics> savedData = item.Value.SavedData
                            .Where(record => !IsLegacyCycleRecord(record))
                            .Where(record => mode == "all" || record.SaveMode == mode)
                            .OrderByDescending(record => record.CreatedAt)
                            .Select(record => new SavedDataStatistics(
                                record.Data,
                                record.Account,
                                record.Password,
                                record.DeviceId,
                                record.SaveMode,
                                record.CreatedAt,
                                record.ActivityCount,
                                record.ActivityDates ?? new Dictionary<string, int>()
                            ))
                            .ToList();

                        int completed = mode switch
                        {
                            "manual" => item.Value.SavedData.Count(record => record.SaveMode == "manual"),
                            "auto" => item.Value.SavedData.Count(record => record.SaveMode == "auto") + Math.Max(0, item.Value.CompletedCycles),
                            _ => GetCompletedCount(item.Value)
                        };
                        int target = mode == "manual" ? completed : item.Value.Target;

                        return new LinkStatistics(
                            item.Key,
                            target,
                            completed,
                            reserved,
                            Math.Max(0, target - completed - reserved),
                            savedData
                        ) { CodeConfigId = item.Value.CodeConfigId };
                    })
                    .OrderBy(item => progress[item.Url].DisplayOrder ?? int.MaxValue)
                    .ToList();

                return new DailyStatistics(
                    date,
                    runType,
                    links.Count,
                    links.Sum(item => item.Target),
                    links.Sum(item => item.Completed),
                    links.Sum(item => item.Reserved),
                    links.Sum(item => item.Remaining),
                    links
                );
            }
            finally { _lock.Release(); }
        }

        public async Task<LinkStatistics> UpdateTargetAsync(
            string requestedDate,
            string requestedRunType,
            string url,
            int target
        )
        {
            string date = requestedDate?.Trim() ?? string.Empty;
            if (!DateTime.TryParseExact(
                date,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _
            ))
                throw new ArgumentException("Ngày phải có định dạng yyyy-MM-dd");
            if (target < 0)
                throw new ArgumentException("Mục tiêu phải là số nguyên từ 0 trở lên");

            string normalizedUrl = url?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedUrl))
                throw new ArgumentException("Thiếu link cần cập nhật mục tiêu");

            string runType = NormalizeRunType(requestedRunType);
            await _lock.WaitAsync();
            try
            {
                LinkProgressFile progress = runType == "no_reg"
                    ? await ReadNoRegAsync(date)
                    : await ReadAsync(date);
                if (!progress.TryGetValue(normalizedUrl, out LinkProgress? link))
                    throw new ArgumentException($"Không tìm thấy link trong dữ liệu ngày {date}");

                link.Target = target;
                link.TargetOverridden = true;
                if (runType == "no_reg") await WriteNoRegAsync(date, progress);
                else await WriteAsync(date, progress);

                int reserved = _reservations.Values.Count(reservation =>
                    reservation.Date == date &&
                    reservation.RunType == runType &&
                    reservation.Url.Equals(normalizedUrl, StringComparison.OrdinalIgnoreCase));
                int completed = GetCompletedCount(link);
                return new LinkStatistics(
                    normalizedUrl,
                    target,
                    completed,
                    reserved,
                    Math.Max(0, target - completed - reserved),
                    []
                ) { CodeConfigId = link.CodeConfigId };
            }
            finally { _lock.Release(); }
        }

        private async Task<LinkProgressFile> ReadAsync(string date)
        {
            string filePath = GetAutoFilePath(date);

            if (!File.Exists(filePath))
            {
                string legacyFilePath = GetLegacyFilePath(date);
                if (File.Exists(legacyFilePath))
                {
                    filePath = legacyFilePath;
                }
            }

            return await ReadProgressFileAsync(filePath);
        }

        private async Task WriteAsync(string date, LinkProgressFile progress)
        {
            string filePath = GetAutoFilePath(date);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            string temporaryPath = filePath + ".tmp";
            await using (FileStream stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, progress, JsonOptions);
            File.Move(temporaryPath, filePath, true);
        }

        private async Task<LinkProgressFile> ReadNoRegAsync(string date)
        {
            return await ReadProgressFileAsync(GetNoRegFilePath(date));
        }

        private static async Task<LinkProgressFile> ReadProgressFileAsync(string filePath)
        {
            if (!File.Exists(filePath)) return new LinkProgressFile();
            try
            {
                await using FileStream stream = File.OpenRead(filePath);
                return await JsonSerializer.DeserializeAsync<LinkProgressFile>(stream, JsonOptions)
                    ?? new LinkProgressFile();
            }
            catch (JsonException)
            {
                string backupPath = filePath + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")
                    + "-" + Guid.NewGuid().ToString("N");
                File.Move(filePath, backupPath);
                return new LinkProgressFile();
            }
        }

        private async Task WriteNoRegAsync(string date, LinkProgressFile progress)
        {
            string filePath = GetNoRegFilePath(date);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            string temporaryPath = filePath + ".tmp";
            await using (FileStream stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, progress, JsonOptions);
            File.Move(temporaryPath, filePath, true);
        }

        private string GetAutoFilePath(string date) => Path.Combine(_directoryPath, date, "auto.json");
        private string GetNoRegFilePath(string date) => Path.Combine(_directoryPath, date, "no_reg.json");
        private string GetLegacyFilePath(string date) => Path.Combine(_directoryPath, $"{date}.json");
        private static (int Minimum, int Maximum) ResolveTargetRange(QuotaLinkItem configured)
        {
            int fallback = Math.Max(1, configured.Target);
            int minimum = Math.Max(1, configured.MinTarget ?? fallback);
            int maximum = Math.Max(1, configured.MaxTarget ?? fallback);
            return minimum <= maximum ? (minimum, maximum) : (maximum, minimum);
        }

        private static string BuildRandomScope(string date, IReadOnlyCollection<QuotaLinkItem> configuredLinks)
        {
            string linksKey = string.Join(
                "|",
                configuredLinks
                    .Select(item => item.Url?.Trim() ?? string.Empty)
                    .Where(url => !string.IsNullOrWhiteSpace(url))
                    .OrderBy(url => url, StringComparer.OrdinalIgnoreCase)
            );
            return $"{date}:{linksKey}";
        }

        public sealed record Reservation(
            string Token,
            string Date,
            string Url,
            int Sequence,
            int Target,
            string RunType,
            int LinkSequence
        );
        public sealed record ScheduledQuotaPlan(
            string RunType,
            IReadOnlyCollection<QuotaLinkItem> ConfiguredLinks,
            string? CodeConfigId = null
        );
        public sealed record ProgressSnapshot(string Url, int Current, int Target, int ActivityCount);
        public sealed record CompletionProgressSnapshot(
            string RunType,
            string Url,
            int Current,
            int Target
        );
        public sealed record CompletionNotificationClaim(
            string Token,
            IReadOnlyList<CompletionProgressSnapshot> Progress
        );
        public sealed record DailyStatistics(
            string Date,
            string RunType,
            int TotalLinks,
            int TotalTarget,
            int TotalCompleted,
            int TotalReserved,
            int TotalRemaining,
            IReadOnlyList<LinkStatistics> Links
        );
        public sealed record LinkStatistics(
            string Url,
            int Target,
            int Completed,
            int Reserved,
            int Remaining,
            IReadOnlyList<SavedDataStatistics> SavedData
        )
        {
            public string? Tag { get; init; }
            public string? CodeConfigId { get; init; }
        }
        public sealed record SavedDataStatistics(
            string Data,
            string Account,
            string Password,
            string DeviceId,
            string SaveMode,
            DateTimeOffset CreatedAt,
            int ActivityCount,
            IReadOnlyDictionary<string, int> ActivityDates
        )
        {
            public string? LoginStatus { get; init; }
            public DateTimeOffset? LoginRunAt { get; init; }
        }
        private sealed class LinkProgressFile : Dictionary<string, LinkProgress> { }
        private static int GetCompletedCount(LinkProgress link) =>
            link.SavedData.Count + Math.Max(0, link.CompletedCycles);

        private static bool IsLegacyCycleRecord(SavedDataRecord record) =>
            record.Data.StartsWith("__cycle__:", StringComparison.OrdinalIgnoreCase);

        private static string NormalizeRunType(string? runType) =>
            string.Equals(runType?.Trim(), "no_reg", StringComparison.OrdinalIgnoreCase)
                ? "no_reg"
                : "reg";

        private sealed class LinkProgress
        {
            public int Target { get; set; }
            public string? CodeConfigId { get; set; }
            public bool TargetOverridden { get; set; }
            public int? DisplayOrder { get; set; }
            public int CompletedCycles { get; set; }
            public List<SavedDataRecord> SavedData { get; set; } = new();
        }
        private sealed class SavedDataRecord
        {
            public string Data { get; set; } = string.Empty;
            public string Account { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string DeviceId { get; set; } = string.Empty;
            public string SaveMode { get; set; } = "auto";
            public DateTimeOffset CreatedAt { get; set; }
            public int ActivityCount { get; set; }
            public Dictionary<string, int> ActivityDates { get; set; } = new();
        }
    }
}
