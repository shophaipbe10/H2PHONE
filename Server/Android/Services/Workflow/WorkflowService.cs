using H2.Server.Android.Helpers;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Models.ProviderConfig;
using ProviderConfigModel = H2.Server.Android.Models.ProviderConfig.ProviderConfig;
using H2.Server.Android.Models.Workflow;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Requests.Workflow;
using H2.Server.Android.Services.Workflow.Helpers;
using H2.Server.Android.Services.ProviderConfig;
using H2.Server.Android.Services.Notifications;
using H2.Server.Android.Services.Adb;
using System.Collections.Concurrent;
using System.Globalization;

namespace H2.Server.Android.Services.Workflow
{
    public sealed class WorkflowService
    {
        private sealed class WorkflowImmediateStopException(string message) : InvalidOperationException(message);
        private sealed record LoginWorkItem(string Code, string Account, string Password, string WorkflowId, string SourceDate);
        private sealed record LoginSelection(int Selected, int SourceTotal, int Completed);
        private sealed record LoginWorkPlan(ConcurrentQueue<LoginWorkItem> Jobs, IReadOnlyList<string> Codes,
            IReadOnlyDictionary<string, LoginSelection> Selections);
        private sealed class LoginProgressState
        {
            private sealed class LinkProgress(int selected, int sourceTotal, int completed)
            {
                public readonly SemaphoreSlim Lock = new(1, 1);
                public readonly int Selected = selected;
                public readonly int SourceTotal = sourceTotal;
                public int LastObservedCompleted = completed;
            }

            private readonly Dictionary<string, LinkProgress> _links;
            private readonly IReadOnlyList<string> _codes;
            private readonly string _sourceDate;

            public LoginProgressState(IEnumerable<string> codes,
                IReadOnlyDictionary<string, LoginSelection> selections, string sourceDate)
            {
                _codes = codes.ToList();
                _links = _codes.ToDictionary(code => code,
                    code => new LinkProgress(selections.GetValueOrDefault(code)?.Selected ?? 0,
                        selections.GetValueOrDefault(code)?.SourceTotal ?? 0,
                        selections.GetValueOrDefault(code)?.Completed ?? 0),
                    StringComparer.OrdinalIgnoreCase);
                _sourceDate = sourceDate;
            }

            public async Task ReportAsync(string code, int interval, bool succeeded, string deviceId,
                WorkflowNodeRequest node, IReadOnlyCollection<string> providerNames,
                TelegramNotificationService telegram, LinkQuotaService quota,
                CancellationToken cancellationToken)
            {
                if (!succeeded || interval <= 0) return;
                LinkProgress link = _links[code];
                await link.Lock.WaitAsync(cancellationToken);
                try
                {
                    LinkQuotaService.DailyStatistics statistics = await quota.GetLoginStatisticsAsync(_sourceDate);
                    LinkQuotaService.LinkStatistics? active = statistics.Links.FirstOrDefault(item =>
                        string.Equals(item.Url, code, StringComparison.OrdinalIgnoreCase));
                    if (active != null && active.Completed > link.LastObservedCompleted &&
                        (active.Completed / interval > link.LastObservedCompleted / interval ||
                            active.Completed == active.Target))
                    {
                        link.LastObservedCompleted = active.Completed;
                        List<(string Code, int Processed, int Total, int Selected, int SourceTotal)> progress = _codes
                            .Select(code =>
                            {
                                LinkQuotaService.LinkStatistics? saved = statistics.Links.FirstOrDefault(link =>
                                    string.Equals(link.Url, code, StringComparison.OrdinalIgnoreCase));
                                LinkProgress item = _links[code];
                                return (code, saved?.Completed ?? 0,
                                    saved?.Target ?? 0, item.Selected, item.SourceTotal);
                            })
                            .ToList();
                        await telegram.SendLoginProgressAsync(deviceId, node, code, providerNames,
                            _sourceDate, progress, cancellationToken);
                    }
                    if (active != null)
                        link.LastObservedCompleted = Math.Max(link.LastObservedCompleted, active.Completed);
                }
                finally { link.Lock.Release(); }
            }
        }
        private const string StopAllLoopsOnErrorKey = "stopAllLoopsOnErrorRequested";
        private readonly WorkflowSqliteService _workflowSqliteService;
        private readonly WorkflowNodeExecutor _workflowNodeExecutor;
        private readonly LinkQuotaService _linkQuotaService;
        private readonly ProviderConfigService _providerConfigService;
        private readonly WorkflowCancellationService _workflowCancellationService;
        private readonly TelegramNotificationService _telegramNotificationService;
        private readonly IRegPhoneSettings _regPhoneSettings;
        private readonly NamedCycleRunNowService _namedCycleRunNow;
        private readonly AdbRestartCoordinator _adbRestartCoordinator;

        public WorkflowService(
            WorkflowSqliteService workflowSqliteService,
            WorkflowNodeExecutor workflowNodeExecutor,
            LinkQuotaService linkQuotaService,
            ProviderConfigService providerConfigService,
            WorkflowCancellationService workflowCancellationService,
            TelegramNotificationService telegramNotificationService,
            IRegPhoneSettings regPhoneSettings,
            NamedCycleRunNowService namedCycleRunNow,
            AdbRestartCoordinator adbRestartCoordinator
        )
        {
            _workflowSqliteService = workflowSqliteService;
            _workflowNodeExecutor = workflowNodeExecutor;
            _linkQuotaService = linkQuotaService;
            _providerConfigService = providerConfigService;
            _workflowCancellationService = workflowCancellationService;
            _telegramNotificationService = telegramNotificationService;
            _regPhoneSettings = regPhoneSettings;
            _namedCycleRunNow = namedCycleRunNow;
            _adbRestartCoordinator = adbRestartCoordinator;
        }

        public async Task<List<WorkflowFileItem>> GetAllAsync()
        {
            List<WorkflowFileItem> workflows =
                await _workflowSqliteService.GetAllAsync();

            return workflows
                .OrderByDescending(item => item.UpdatedAt)
                .ToList();
        }

        public Task<WorkflowFileItem?> GetByIdAsync(string id)
        {
            return _workflowSqliteService.GetByIdAsync(id);
        }

        public Task<WorkflowFileItem> SaveAsync(
            SaveWorkflowRequest request
        )
        {
            return _workflowSqliteService.SaveAsync(request);
        }

        public Task<bool> DeleteAsync(string id)
        {
            return _workflowSqliteService.DeleteAsync(id);
        }

        public async Task<object> RunAsync(
            RunWorkflowRequest request,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError = null,
            Action<string>? onWarning = null,
            Func<string, string, string?, Task>? onStatusChanged = null,
            Action<string>? onDeviceFinished = null
        )
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(randomDeviceInfoAsync);
            ArgumentNullException.ThrowIfNull(changeDeviceInfoAsync);

            List<object> results = new();

            if (request.DeviceIds == null || request.DeviceIds.Count == 0)
            {
                return new
                {
                    success = false,
                    message = "Không có device để chạy workflow",
                    total = 0,
                    results
                };
            }

            await LoadWorkflowDataAsync(request);
            string? rootWorkflowName = string.IsNullOrWhiteSpace(request.WorkflowId)
                ? null
                : (await _workflowSqliteService.GetByIdAsync(request.WorkflowId))?.Name;
            LoginWorkPlan? loginPlan = await PrepareLoginJobsAsync(request);
            ConcurrentQueue<LoginWorkItem>? loginJobs = loginPlan?.Jobs;
            LoginProgressState? loginProgress = loginPlan == null ? null :
                new LoginProgressState(loginPlan.Codes, loginPlan.Selections,
                    request.LoginDate!);

            if (request.Nodes == null || request.Nodes.Count == 0)
            {
                return new
                {
                    success = false,
                    message = "Workflow không có node",
                    total = request.DeviceIds.Count,
                    results
                };
            }

            WorkflowNodeRequest? startNode =
                request.Nodes.FirstOrDefault(node =>
                    string.Equals(
                        node.Type,
                        "start",
                        StringComparison.OrdinalIgnoreCase
                    )
                );

            if (startNode == null)
            {
                return new
                {
                    success = false,
                    message = "Không tìm thấy node start",
                    total = request.DeviceIds.Count,
                    results
                };
            }

            Dictionary<string, WorkflowNodeRequest> nodeById =
                BuildNodeDictionary(request.Nodes);

            Dictionary<string, List<WorkflowEdgeRequest>> edgesBySource =
                BuildEdgesBySourceDictionary(request.Edges);

            async Task<object> RunOneDeviceAsync(string deviceId)
            {
                using WorkflowCancellationService.ExecutionLease execution =
                    _workflowCancellationService.BeginExecution(deviceId);
                Func<string, string?, Task>? deviceStatusChanged =
                    onStatusChanged == null
                        ? null
                        : (descriptionStatus, errorMessage) =>
                            onStatusChanged(deviceId, descriptionStatus, errorMessage);

                try
                {
                    return await RunDeviceWorkflowAsync(
                        deviceId, startNode, nodeById, edgesBySource,
                        randomDeviceInfoAsync, changeDeviceInfoAsync,
                        onError, onWarning, deviceStatusChanged,
                        new Dictionary<string, object?>
                        {
                            ["workflowName"] = rootWorkflowName,
                            ["rootWorkflowName"] = rootWorkflowName,
                            ["__currentWorkflowId"] = request.WorkflowId,
                            ["loginJobs"] = loginJobs,
                            ["loginProgress"] = loginProgress
                        });
                }
                finally
                {
                    if (loginPlan == null)
                        onDeviceFinished?.Invoke(deviceId);
                }
            }

            bool isParallel = string.Equals(
                request.RunMode,
                "parallel",
                StringComparison.OrdinalIgnoreCase
            );
            DateTime loginRunDate = DateTime.Now.Date;
            bool gracefulStopped = false;
            string? loginExhaustedError = null;
            try
            {
                while (true)
                {
                    results.Clear();
                    if (isParallel)
                    {
                        IEnumerable<Task<object>> tasks = request.DeviceIds.Select(RunOneDeviceAsync);

                        object[] parallelResults = await Task.WhenAll(tasks);

                        results.AddRange(parallelResults);
                    }
                    else
                    {
                        foreach (string deviceId in request.DeviceIds)
                            results.Add(await RunOneDeviceAsync(deviceId));
                    }

                    gracefulStopped = request.DeviceIds.Any(_workflowCancellationService.ShouldStopAfterCurrentCycle);
                    if (loginPlan == null || results.Any(result =>
                        result.GetType().GetProperty("stopped")?.GetValue(result) is true ||
                        result.GetType().GetProperty("hasError")?.GetValue(result) is true) || gracefulStopped)
                        break;

                    LinkQuotaService.DailyStatistics loginStatistics =
                        await _linkQuotaService.GetLoginStatisticsAsync(request.LoginDate!);
                    int unfinishedLogins = loginStatistics.TotalRemaining;
                    if (unfinishedLogins > 0)
                    {
                        loginPlan = await PrepareLoginJobsAsync(request, allowEmpty: true)
                            ?? throw new InvalidOperationException("Không thể tạo lại danh sách AUTO LOGIN");
                        if (loginPlan.Jobs.IsEmpty)
                        {
                            loginExhaustedError = $"AUTO LOGIN còn {unfinishedLogins} tài khoản chưa hoàn thành nhưng không còn tài khoản Gmail phù hợp để thử";
                            if (onStatusChanged != null)
                                foreach (string deviceId in request.DeviceIds)
                                    await onStatusChanged(deviceId, "AUTO LOGIN thất bại", loginExhaustedError);
                            break;
                        }
                        if (onStatusChanged != null)
                            foreach (string deviceId in request.DeviceIds)
                                await onStatusChanged(deviceId,
                                    $"AUTO LOGIN còn {unfinishedLogins} tài khoản, lấy lượt khác sau 10 giây", null);
                        using (var retryCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                            request.DeviceIds.Select(_workflowCancellationService.GetToken).ToArray()))
                            await Task.Delay(TimeSpan.FromSeconds(10), retryCancellation.Token);
                        loginJobs = loginPlan.Jobs;
                        loginProgress = new LoginProgressState(loginPlan.Codes,
                            loginPlan.Selections, request.LoginDate!);
                        continue;
                    }

                    if (onStatusChanged != null)
                        foreach (string deviceId in request.DeviceIds)
                            await onStatusChanged(deviceId, "AUTO LOGIN đang chờ sang ngày mới", null);
                    while (DateTime.Now.Date == loginRunDate)
                    {
                        foreach (string deviceId in request.DeviceIds)
                        {
                            _workflowCancellationService.GetToken(deviceId).ThrowIfCancellationRequested();
                            await WaitForPendingAdbRestartAsync(
                                deviceId,
                                onStatusChanged == null ? null : (status, error) => onStatusChanged(deviceId, status, error),
                                _workflowCancellationService.GetToken(deviceId)
                            );
                        }
                        if (request.DeviceIds.Any(_workflowCancellationService.ShouldStopAfterCurrentCycle))
                            break;
                        TimeSpan untilNextDay = loginRunDate.AddDays(1) - DateTime.Now;
                        await Task.Delay(untilNextDay < TimeSpan.FromSeconds(30)
                            ? untilNextDay : TimeSpan.FromSeconds(30));
                    }
                    if (request.DeviceIds.Any(_workflowCancellationService.ShouldStopAfterCurrentCycle))
                    {
                        gracefulStopped = true;
                        break;
                    }

                    loginRunDate = DateTime.Now.Date;
                    request.LoginDate = DateOnly.FromDateTime(loginRunDate.AddDays(-1)).ToString("yyyy-MM-dd");
                    foreach (string deviceId in request.DeviceIds)
                        _workflowCancellationService.SetLoginDate(deviceId, request.LoginDate);
                    if (onStatusChanged != null)
                        foreach (string deviceId in request.DeviceIds)
                            await onStatusChanged(deviceId, $"AUTO LOGIN tiếp tục với tài khoản ngày {request.LoginDate}", null);
                    loginPlan = await PrepareLoginJobsAsync(request, allowEmpty: true)
                        ?? throw new InvalidOperationException("Không thể tạo danh sách Login cho ngày mới");
                    loginJobs = loginPlan.Jobs;
                    loginProgress = new LoginProgressState(loginPlan.Codes,
                        loginPlan.Selections, request.LoginDate);
                }
            }
            catch (OperationCanceledException)
            {
                return new { success = false, hasError = false, stopped = true,
                    message = "Đã dừng workflow", total = request.DeviceIds.Count, results };
            }
            finally
            {
                if (loginPlan != null)
                    foreach (string deviceId in request.DeviceIds)
                        onDeviceFinished?.Invoke(deviceId);
            }

            bool hasError = loginExhaustedError != null || results.Any(result =>
            {
                object? value = result
                    .GetType()
                    .GetProperty("hasError")
                    ?.GetValue(result);

                return value is true;
            });
            bool stopped = gracefulStopped || results.Any(result =>
            {
                object? value = result.GetType().GetProperty("stopped")?.GetValue(result);
                return value is true;
            });

            return new
            {
                success = !hasError && !stopped,
                hasError,
                stopped,
                message = stopped
                    ? "Đã dừng workflow"
                    : hasError
                    ? loginExhaustedError ?? "Đã chạy workflow nhưng có lỗi"
                    : "Đã chạy workflow thành công",
                total = request.DeviceIds.Count,
                results
            };
        }

        private async Task LoadWorkflowDataAsync(
            RunWorkflowRequest request
        )
        {
            if (string.IsNullOrWhiteSpace(request.WorkflowId))
            {
                return;
            }

            WorkflowFileItem? workflow =
                await _workflowSqliteService.GetByIdAsync(
                    request.WorkflowId.Trim()
                );

            if (workflow == null)
            {
                throw new KeyNotFoundException(
                    "Không tìm thấy workflow"
                );
            }

            request.Nodes = workflow.Nodes;
            request.Edges = workflow.Edges;
        }

        private async Task<LoginWorkPlan?> PrepareLoginJobsAsync(RunWorkflowRequest request, bool allowEmpty = false)
        {
            if (string.IsNullOrWhiteSpace(request.LoginDate)) return null;
            if (string.IsNullOrWhiteSpace(request.WorkflowId)) throw new ArgumentException("Login cần workflow đã lưu");
            WorkflowFileItem workflow = await _workflowSqliteService.GetByIdAsync(request.WorkflowId)
                ?? throw new KeyNotFoundException("Không tìm thấy workflow Login");
            if (!DateOnly.TryParseExact(request.LoginDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
                throw new ArgumentException("Ngày Login hoặc tỷ lệ Login không hợp lệ");
            WorkflowCycleConfig? cycle = workflow.Nodes
                .Where(node => node.Type.Equals("workflow_cycle", StringComparison.OrdinalIgnoreCase))
                .Select(node => WorkflowNodeConfigParser.Parse<WorkflowCycleConfigWrapper>(node)?.WorkflowCycle)
                .FirstOrDefault(config => config != null &&
                    (config.DefaultRunType == "login" || config.Rules.Any(rule => rule.Enabled && rule.RunType == "login")));
            if (cycle == null) throw new ArgumentException("Workflow cần node chu kỳ chọn Login để chọn ngày Login");
            var provider = await _providerConfigService.GetProviderConfigAsync();
            CodeSetConfig codeSet = ResolveSelectedCodeSet(cycle, provider);
            List<string> configuredCodes = codeSet.Codes
                .Where(item => item.Enabled && !string.IsNullOrWhiteSpace(item.Value))
                .Select(item => item.Value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            Dictionary<string, string> accountTypes = configuredCodes.ToDictionary(code => code, code =>
            {
                WorkflowCycleRule? rule = cycle.Rules.FirstOrDefault(item => item.Enabled && item.RunType == "login" &&
                    (string.IsNullOrWhiteSpace(item.CodeValue) || item.CodeValue == "__all_codes__" ||
                     string.Equals(item.CodeValue, code, StringComparison.OrdinalIgnoreCase)));
                return rule?.LoginAccountType ?? cycle.LoginAccountType;
            }, StringComparer.OrdinalIgnoreCase);
            LinkQuotaService.DailyStatistics statistics = await _linkQuotaService.PrepareLoginStatisticsAsync(
                request.LoginDate, codeSet, accountTypes);
            LinkQuotaService.DailyStatistics regStatistics = await _linkQuotaService.GetDailyStatisticsAsync(
                request.LoginDate, "all", "reg");
            Dictionary<string, LoginSelection> selections = configuredCodes.ToDictionary(code => code, code =>
            {
                int selected = statistics.Links.FirstOrDefault(link =>
                    string.Equals(link.Url, code, StringComparison.OrdinalIgnoreCase))?.SavedData.Count ?? 0;
                int sourceTotal = regStatistics.Links.FirstOrDefault(link =>
                    string.Equals(link.Url, code, StringComparison.OrdinalIgnoreCase))?.SavedData
                    .Where(item => !string.IsNullOrWhiteSpace(item.Account))
                    .Select(item => item.Account)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() ?? 0;
                int completed = statistics.Links.FirstOrDefault(link =>
                    string.Equals(link.Url, code, StringComparison.OrdinalIgnoreCase))?.Completed ?? 0;
                return new LoginSelection(selected, sourceTotal, completed);
            }, StringComparer.OrdinalIgnoreCase);
            List<List<LoginWorkItem>> jobsByLink = new();
            foreach (string code in configuredCodes)
            {
                LinkQuotaService.LinkStatistics? link = statistics.Links.FirstOrDefault(item =>
                    string.Equals(item.Url, code, StringComparison.OrdinalIgnoreCase));
                if (link == null) continue;
                WorkflowCycleRule? rule = cycle.Rules.FirstOrDefault(item => item.Enabled && item.RunType == "login" &&
                    (string.IsNullOrWhiteSpace(item.CodeValue) || item.CodeValue == "__all_codes__" ||
                     string.Equals(item.CodeValue, code, StringComparison.OrdinalIgnoreCase)));
                string accountType = rule?.LoginAccountType ?? cycle.LoginAccountType;
                string workflowId = rule?.WorkflowId ?? cycle.DefaultWorkflowId ?? string.Empty;
                if (string.IsNullOrWhiteSpace(workflowId)) throw new ArgumentException($"Link {code} chưa chọn luồng Login");
                var accounts = link.SavedData.Where(item => item.LoginStatus == "pending" &&
                    !string.IsNullOrWhiteSpace(item.Account) &&
                    (accountType == "gmail" ? item.Account.Contains('@') : !item.Account.Contains('@')))
                    .GroupBy(item => item.Account, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.OrderByDescending(item => item.CreatedAt).First())
                    .ToList();
                Shuffle(accounts);
                List<LoginWorkItem> linkJobs = accounts.Select(item => new LoginWorkItem(code,
                    item.Account, item.Password, workflowId, request.LoginDate)).ToList();
                if (linkJobs.Count > 0) jobsByLink.Add(linkJobs);
            }
            if (jobsByLink.Count == 0 && allowEmpty)
                return new LoginWorkPlan(new ConcurrentQueue<LoginWorkItem>(), configuredCodes, selections);
            if (jobsByLink.Count == 0)
                throw new ArgumentException("Không có tài khoản phù hợp trong thống kê ngày đã chọn");
            IReadOnlyList<string> linkSchedule = await _linkQuotaService.BuildLoginLinkScheduleAsync(
                jobsByLink.Select(linkJobs => new LinkQuotaService.LoginLinkProgress(
                    linkJobs[0].Code, linkJobs.Count)).ToList(), cycle.Mode ?? "random", request.LoginDate);
            Dictionary<string, Queue<LoginWorkItem>> accountsByLink = jobsByLink.ToDictionary(
                linkJobs => linkJobs[0].Code, linkJobs => new Queue<LoginWorkItem>(linkJobs),
                StringComparer.OrdinalIgnoreCase);
            List<LoginWorkItem> jobs = linkSchedule.Select(code => accountsByLink[code].Dequeue()).ToList();
            return new LoginWorkPlan(new ConcurrentQueue<LoginWorkItem>(jobs), configuredCodes, selections);
        }

        internal static CodeSetConfig ResolveSelectedCodeSet(
            WorkflowCycleConfig cycle,
            ProviderConfigModel provider)
        {
            if (string.IsNullOrWhiteSpace(cycle.CodeConfigId))
                throw new ArgumentException("Không tìm thấy bộ code mặc định đã chọn");

            return provider.CodeConfigs.FirstOrDefault(item =>
                string.Equals(item.Id, cycle.CodeConfigId, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException("Không tìm thấy bộ code mặc định đã chọn");
        }

        private static void Shuffle<T>(IList<T> items)
        {
            for (int index = items.Count - 1; index > 0; index--)
            {
                int swapIndex = Random.Shared.Next(index + 1);
                (items[index], items[swapIndex]) = (items[swapIndex], items[index]);
            }
        }

        private async Task<object> RunDeviceWorkflowAsync(
            string deviceId,
            WorkflowNodeRequest startNode,
            IReadOnlyDictionary<string, WorkflowNodeRequest> nodeById,
            IReadOnlyDictionary<string, List<WorkflowEdgeRequest>> edgesBySource,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged = null,
            Dictionary<string, object?>? sharedVariables = null,
            Func<WorkflowNodeRequest, Task>? onNodeSucceeded = null
        )
        {
            Dictionary<string, object?> variables = sharedVariables ?? new();
            WorkflowFallbackHelper.Apply(
                (await _providerConfigService.GetProviderConfigAsync()).Fallbacks,
                variables);
            List<object> errors = new();
            bool stoppedByFailedJoin = false;
            CancellationToken cancellationToken = _workflowCancellationService.GetToken(deviceId);
            WorkflowNodeRequest? currentNode = startNode;

            try
            {
                await WaitForPendingAdbRestartAsync(
                    deviceId,
                    onStatusChanged,
                    cancellationToken
                );
                HashSet<string> visitedNodeIds =
                    new(StringComparer.OrdinalIgnoreCase);

                while (currentNode != null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (string.IsNullOrWhiteSpace(currentNode.Id))
                    {
                        string actionText =
                            currentNode.ActionText.Trim();

                        const string errorMessage =
                            "Node không có ID";

                        errors.Add(new
                        {
                            nodeId = string.Empty,
                            nodeType = currentNode.Type,
                            actionText,
                            message = errorMessage
                        });

                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            $"{actionText} thất bại",
                            errorMessage
                        );

                        break;
                    }

                    if (!visitedNodeIds.Add(currentNode.Id))
                    {
                        string actionText =
                            currentNode.ActionText.Trim();

                        string errorMessage =
                            $"Workflow bị lặp vòng tại node: " +
                            $"{currentNode.Type}";

                        errors.Add(new
                        {
                            nodeId = currentNode.Id,
                            nodeType = currentNode.Type,
                            actionText,
                            message = errorMessage
                        });

                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            $"{actionText} thất bại",
                            errorMessage
                        );

                        break;
                    }

                    if (currentNode.Type.Equals("workflow_cycle", StringComparison.OrdinalIgnoreCase))
                    {
                        await RunWorkflowCycleAsync(
                            deviceId, currentNode, randomDeviceInfoAsync, changeDeviceInfoAsync,
                            onError, onWarning, onStatusChanged, variables
                        );
                        break;
                    }

                    bool nodeSucceeded = await RunNodeSafeAsync(
                        deviceId,
                        currentNode,
                        variables,
                        errors,
                        randomDeviceInfoAsync,
                        changeDeviceInfoAsync,
                        onError,
                        onWarning,
                        onStatusChanged,
                        onNodeSucceeded
                    );

                    bool hasCaptchaText = true;
                    if (currentNode.Type.Equals("captcha", StringComparison.OrdinalIgnoreCase))
                    {
                        CaptchaConfig? captchaConfig = WorkflowNodeConfigParser.Parse<CaptchaConfigWrapper>(currentNode)?.Captcha;
                        string captchaVariable = string.IsNullOrWhiteSpace(captchaConfig?.VariableName)
                            ? "captchaText" : captchaConfig.VariableName.Trim();
                        hasCaptchaText = !string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, captchaVariable));
                    }
                    if (nodeSucceeded && hasCaptchaText &&
                        !currentNode.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase) &&
                        WorkflowNodeConfigParser.Parse<NodeBaseConfig>(currentNode)?.IncrementAccountActivity == true)
                    {
                        string? sourceDate = variables.TryGetValue("activitySourceDate", out object? dateValue)
                            ? dateValue?.ToString() : null;
                        string account = variables.TryGetValue("account", out object? accountValue)
                            ? accountValue?.ToString() ?? string.Empty : string.Empty;
                        string? code = variables.TryGetValue("code", out object? linkValue) ? linkValue?.ToString() : null;
                        if (string.IsNullOrWhiteSpace(sourceDate) || string.IsNullOrWhiteSpace(code))
                            onWarning?.Invoke("Không có ngày hoặc CODE của lượt đăng ký để tăng hoạt động");
                        else if (!await _linkQuotaService.IncrementActivityAsync(account, sourceDate, code))
                            onWarning?.Invoke($"Không tìm thấy tài khoản {account} trong lượt đăng ký để tăng hoạt động");
                    }
                    if (nodeSucceeded && onNodeSucceeded != null &&
                        !currentNode.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase))
                        await onNodeSucceeded(currentNode);

                    if (variables.ContainsKey(StopAllLoopsOnErrorKey))
                        break;

                    if (!nodeSucceeded && currentNode.Type.Equals(
                        "repeat_recaptcha", StringComparison.OrdinalIgnoreCase))
                        break;

                    if (variables.ContainsKey("stopWorkflowImmediately"))
                        break;

                    if (variables.ContainsKey("restartWorkflowCycleRequested"))
                        break;

                    if (
                        variables.Remove("restartWorkflowCycle") &&
                        !nodeSucceeded
                    )
                    {
                        variables["restartWorkflowCycleRequested"] = true;
                        break;
                    }

                    if (variables.TryGetValue("workflowQuotaCompleted", out object? completed) && completed is true)
                    {
                        break;
                    }

                    if (
                        !nodeSucceeded &&
                        (string.Equals(currentNode.Type, "install_app", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(currentNode.Type, "join_flow", StringComparison.OrdinalIgnoreCase))
                    )
                    {
                        stoppedByFailedJoin = currentNode.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase);
                        break;
                    }

                    if (string.Equals(
                        currentNode.Type,
                        "end",
                        StringComparison.OrdinalIgnoreCase
                    ))
                    {
                        break;
                    }

                    currentNode = GetNextNode(
                        currentNode.Id,
                        nodeById,
                        edgesBySource,
                        currentNode,
                        variables,
                        errors
                    );
                }

                bool hasError =
                    errors.Count > 0;
                variables["workflowRunSucceeded"] = !hasError;

                return new
                {
                    deviceId,
                    success = !hasError,
                    hasError,
                    stoppedByFailedJoin,
                    errorCount = errors.Count,
                    message = hasError
                        ? "Run workflow completed with errors"
                        : "Run workflow success",
                    variables,
                    errors
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                variables["workflowRunSucceeded"] = false;
                if (onNodeSucceeded == null)
                    await StatusNotifier.NotifyAsync(onStatusChanged, "Đã dừng workflow");

                return new
                {
                    deviceId,
                    success = false,
                    stopped = true,
                    hasError = false,
                    errorCount = errors.Count,
                    message = "Đã dừng workflow",
                    variables,
                    errors
                };
            }
            catch (Exception exception)
            {
                variables["workflowRunSucceeded"] = false;
                onError?.Invoke(
                    exception,
                    $"Run workflow failed: {deviceId}"
                );
                string failedAction = string.IsNullOrWhiteSpace(currentNode?.ActionText)
                    ? "Workflow" : currentNode.ActionText.Trim();
                await StatusNotifier.NotifyAsync(onStatusChanged,
                    $"{failedAction} thất bại", exception.Message);

                errors.Add(new
                {
                    nodeId = string.Empty,
                    nodeType = string.Empty,
                    actionText = string.Empty,
                    message = exception.Message
                });

                return new
                {
                    deviceId,
                    success = false,
                    hasError = true,
                    fatalError = true,
                    errorCount = errors.Count,
                    message = exception.Message,
                    variables,
                    errors
                };
            }
            finally
            {
                bool deferLinkQuotaRelease =
                    variables.TryGetValue("deferLinkQuotaRelease", out object? deferValue) &&
                    deferValue is true;
                if (!deferLinkQuotaRelease)
                    await _workflowNodeExecutor.ReleaseLinkQuotaReservationAsync(variables);
            }
        }

        private async Task RunWorkflowCycleAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            Dictionary<string, object?> variables
        )
        {
            WorkflowCycleConfigWrapper? configWrapper = WorkflowNodeConfigParser
                .Parse<WorkflowCycleConfigWrapper>(node);
            WorkflowCycleConfig? config = configWrapper?.WorkflowCycle;
            if (config == null)
                throw new Exception("Node vòng lặp chưa có cấu hình");

            if (variables.TryGetValue("loginJobs", out object? jobsValue) &&
                jobsValue is ConcurrentQueue<LoginWorkItem> loginJobs)
            {
                LoginProgressState? progressState = variables.TryGetValue("loginProgress", out object? progressValue)
                    ? progressValue as LoginProgressState : null;
                int failedLogins = 0;
                bool stopAfterCurrentLogin = false;
                try
                {
                    while (true)
                    {
                        _workflowCancellationService.GetToken(deviceId).ThrowIfCancellationRequested();
                        await WaitForPendingAdbRestartAsync(
                            deviceId,
                            onStatusChanged,
                            _workflowCancellationService.GetToken(deviceId)
                        );
                        if (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId))
                        {
                            stopAfterCurrentLogin = true;
                            break;
                        }
                        if (!loginJobs.TryDequeue(out LoginWorkItem? job)) break;
                        if (!await _linkQuotaService.TryClaimLoginAsync(job.SourceDate, job.Code, job.Account))
                            continue;
                        _workflowCancellationService.SetCurrentCode(deviceId, job.Code);
                        Dictionary<string, object?> loginVariables = new()
                        {
                            ["code"] = job.Code,
                            ["account"] = job.Account,
                            ["password"] = job.Password,
                            ["activitySourceDate"] = job.SourceDate,
                            ["rootWorkflowName"] = variables.GetValueOrDefault("rootWorkflowName"),
                            ["runType"] = "login"
                        };
                        bool loginSucceeded = false;
                        try
                        {
                            loginSucceeded = await RunSavedWorkflowAsync(job.WorkflowId, deviceId, loginVariables,
                                randomDeviceInfoAsync, changeDeviceInfoAsync, onError, onWarning, onStatusChanged);
                            if (!loginSucceeded) failedLogins++;
                        }
                        catch (OperationCanceledException) { throw; }
                        catch (Exception exception)
                        {
                            failedLogins++;
                            onError?.Invoke(exception, $"Login thất bại: deviceId={deviceId}, link={job.Code}, account={job.Account}");
                        }
                        finally
                        {
                            if (_workflowCancellationService.GetToken(deviceId).IsCancellationRequested)
                                loginSucceeded = false;
                            await _linkQuotaService.FinishLoginAsync(job.SourceDate, job.Code,
                                job.Account, loginSucceeded,
                                canceled: _workflowCancellationService.GetToken(deviceId).IsCancellationRequested);
                        }
                        if (progressState != null)
                        {
                            try
                            {
                                await progressState.ReportAsync(job.Code,
                                    config.TelegramProgressInterval, loginSucceeded, deviceId, node,
                                    loginVariables.TryGetValue("cycleProviderNames", out object? providerNamesValue) &&
                                        providerNamesValue is List<string> providerNames
                                        ? providerNames
                                        : Array.Empty<string>(),
                                    _telegramNotificationService, _linkQuotaService,
                                    _workflowCancellationService.GetToken(deviceId));
                            }
                            catch (Exception exception) when (
                                WorkflowCancellationPolicy.ShouldPropagate(
                                    exception,
                                    _workflowCancellationService.GetToken(deviceId)))
                            {
                                throw;
                            }
                            catch (Exception exception)
                            {
                                onWarning?.Invoke($"Không gửi được tiến độ AUTO LOGIN lên Telegram: {exception.Message}");
                            }
                        }
                        if (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId))
                        {
                            stopAfterCurrentLogin = true;
                            break;
                        }
                    }
                }
                finally
                {
                    variables.Remove("loginJobs");
                    variables.Remove("loginProgress");
                    _workflowCancellationService.SetCurrentCode(deviceId, null);
                }
                if (stopAfterCurrentLogin)
                {
                    await StatusNotifier.NotifyAsync(onStatusChanged,
                        "Đã dừng AUTO LOGIN sau khi hoàn tất lượt hiện tại");
                    return;
                }
                if (failedLogins > 0)
                    onWarning?.Invoke($"Có {failedLogins} tài khoản Login chưa thành công; sẽ thử lại sau lượt này");
                return;
            }
            if (string.Equals(config.DefaultRunType, "login", StringComparison.OrdinalIgnoreCase) ||
                config.Rules.Any(rule => string.Equals(rule.RunType, "login", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Luồng Login cần chọn ngày và tỷ lệ trong hộp Chạy luồng");

            bool useLegacyConfig = string.IsNullOrWhiteSpace(config.CodeConfigId) &&
                string.IsNullOrWhiteSpace(config.ScheduleConfigId) && config.Links.Count > 0;
            ScheduleConfig? schedule = null;
            List<WorkflowCycleRule> rules = new();
            WorkflowCycleRule? triggerRule = null;
            Dictionary<int, LinkQuotaService.ScheduledQuotaPlan> plansByPosition = new();
            Dictionary<(int Position, string Url), LinkQuotaService.ScheduledQuotaPlan> codePlans = new();
            IReadOnlyCollection<QuotaLinkItem> BuildQuotaLinks(CodeSetConfig codeSet) =>
                codeSet.Codes.Where(item => item.Enabled).Select(item => new QuotaLinkItem
                {
                    Url = item.Value,
                    Target = item.Quota,
                    MinTarget = item.QuotaMin,
                    MaxTarget = item.QuotaMax
                }).ToList();
            LinkQuotaService.ScheduledQuotaPlan defaultPlan;

            if (useLegacyConfig)
            {
                defaultPlan = new("reg", config.Links.Cast<QuotaLinkItem>().ToList());
            }
            else
            {
                ProviderConfigModel savedConfig =
                    await _providerConfigService.GetProviderConfigAsync();
                schedule = savedConfig.ScheduleConfigs.FirstOrDefault(item =>
                    string.Equals(item.Id, config.ScheduleConfigId, StringComparison.OrdinalIgnoreCase));
                CodeSetConfig? defaultCodeSet = savedConfig.CodeConfigs.FirstOrDefault(item =>
                    string.Equals(item.Id, config.CodeConfigId, StringComparison.OrdinalIgnoreCase));
                if (defaultCodeSet == null) throw new Exception("Không tìm thấy bộ code mặc định đã chọn");
                if (schedule == null) throw new Exception("Không tìm thấy mẫu lượt đã chọn trong Cấu hình lượt");

                rules = ResolveScheduleRules(config.Rules, schedule);
                if (rules.Count == 0) _namedCycleRunNow.Complete(deviceId);
                triggerRule = config.EnableChildWorkflowTrigger
                    ? ResolveScheduleRule(config.TriggerRule, schedule)
                    : null;
                defaultPlan = new(
                    NormalizeRunType(config.DefaultRunType), BuildQuotaLinks(defaultCodeSet), defaultCodeSet.Id);
                foreach (WorkflowCycleRule rule in rules)
                {
                    CodeSetConfig ruleCodeSet = string.IsNullOrWhiteSpace(rule.CodeConfigId)
                        ? defaultCodeSet
                        : savedConfig.CodeConfigs.FirstOrDefault(item =>
                            string.Equals(item.Id, rule.CodeConfigId, StringComparison.OrdinalIgnoreCase))
                            ?? throw new Exception("Không tìm thấy bộ code đã chọn cho rule lượt");
                    LinkQuotaService.ScheduledQuotaPlan plan = new(
                        NormalizeRunType(rule.RunType), BuildQuotaLinks(ruleCodeSet), ruleCodeSet.Id);
                    foreach (int rulePosition in ParsePositions(rule.Positions))
                    {
                        if (IsAllCodesRule(rule))
                            plansByPosition.TryAdd(rulePosition, plan);
                        else
                            codePlans.TryAdd((rulePosition, rule.CodeValue!.Trim().ToUpperInvariant()), plan with
                            {
                                ConfiguredLinks = plan.ConfiguredLinks.Where(link =>
                                    string.Equals(link.Url?.Trim(), rule.CodeValue!.Trim(), StringComparison.OrdinalIgnoreCase)).ToList()
                            });
                    }
                }
            }

            if (defaultPlan.ConfiguredLinks.Count == 0 || plansByPosition.Values.Any(plan => plan.ConfiguredLinks.Count == 0))
                throw new Exception("Bộ code dùng trong vòng lặp không có code đang bật");

            int consecutiveErrors = 0;
            int maxErrors = Math.Max(1, config.MaxConsecutiveErrors);
            List<string> consecutiveErrorDetails = new();
            Dictionary<string, string> reportedNodeErrors =
                new(StringComparer.OrdinalIgnoreCase);
            CancellationToken cancellationToken = _workflowCancellationService.GetToken(deviceId);
            while (consecutiveErrors < maxErrors)
            {
                _workflowCancellationService.SetCurrentCode(deviceId, null);
                if (variables.TryGetValue("waitingWorkflowStopAfterDate", out object? stopDateValue) &&
                    DateOnly.TryParse(stopDateValue?.ToString(), out DateOnly stopDate) &&
                    DateOnly.FromDateTime(DateTime.Now) > stopDate)
                    return;
                cancellationToken.ThrowIfCancellationRequested();
                await WaitForPendingAdbRestartAsync(
                    deviceId,
                    onStatusChanged,
                    cancellationToken
                );
                if (!useLegacyConfig)
                {
                    ProviderConfigModel latestConfig =
                        await _providerConfigService.GetProviderConfigAsync();
                    IReadOnlyCollection<QuotaLinkItem>? LatestLinks(string? codeConfigId)
                    {
                        CodeSetConfig? set = latestConfig.CodeConfigs.FirstOrDefault(item =>
                            string.Equals(item.Id, codeConfigId, StringComparison.OrdinalIgnoreCase));
                        return set == null ? null : BuildQuotaLinks(set);
                    }
                    IReadOnlyCollection<QuotaLinkItem>? latestDefaultLinks = LatestLinks(defaultPlan.CodeConfigId);
                    if (latestDefaultLinks != null)
                        defaultPlan = defaultPlan with { ConfiguredLinks = latestDefaultLinks };
                    plansByPosition = plansByPosition.ToDictionary(item => item.Key, item =>
                    {
                        IReadOnlyCollection<QuotaLinkItem>? links = LatestLinks(item.Value.CodeConfigId);
                        return links == null ? item.Value : item.Value with { ConfiguredLinks = links };
                    });
                    codePlans = codePlans.ToDictionary(item => item.Key, item =>
                    {
                        IReadOnlyCollection<QuotaLinkItem>? links = LatestLinks(item.Value.CodeConfigId);
                        return links == null ? item.Value : item.Value with
                        {
                            ConfiguredLinks = links.Where(link => string.Equals(
                                link.Url?.Trim(), item.Key.Url, StringComparison.OrdinalIgnoreCase)).ToList()
                        };
                    });
                }
                if (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId))
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Đã dừng sau khi hoàn tất lượt hiện tại"
                    );
                    return;
                }

                bool useNamedRules = !useLegacyConfig && _regPhoneSettings.IsEnabled;
                bool forceNamedRule = useNamedRules && rules.Count > 0 &&
                    _namedCycleRunNow.TryClaim(deviceId);
                IReadOnlyDictionary<int, LinkQuotaService.ScheduledQuotaPlan> activePlansByPosition =
                    useNamedRules
                        ? plansByPosition
                        : new Dictionary<int, LinkQuotaService.ScheduledQuotaPlan>();

                LinkQuotaService.Reservation? reservation = useLegacyConfig
                    ? await _linkQuotaService.ReserveAsync(config.Links, config.Mode ?? "random")
                    : await _linkQuotaService.ReserveScheduledAsync(
                        defaultPlan,
                        activePlansByPosition,
                        schedule!.CycleLength,
                        config.Mode ?? "random",
                        useNamedRules ? codePlans : null
                    );
                if (reservation == null)
                {
                    _workflowCancellationService.SetNamedCycleRuleActive(deviceId, false);
                    WorkflowFileItem? waitingWorkflow = null;
                    if (config.AutoContinueNextDay && !string.IsNullOrWhiteSpace(config.WaitingWorkflowId))
                    {
                        waitingWorkflow = await _workflowSqliteService.GetByIdAsync(config.WaitingWorkflowId.Trim());
                        if (waitingWorkflow == null)
                            throw new Exception("Không tìm thấy workflow chạy trong lúc chờ ngày mới");
                    }
                    LinkQuotaService.CompletionNotificationClaim? completionClaim =
                        await _linkQuotaService.TryClaimCompletionNotificationAsync(
                            defaultPlan,
                            plansByPosition
                        );
                    if (completionClaim != null)
                    {
                        try
                        {
                            await _telegramNotificationService.SendAllQuotasCompletedAsync(
                                deviceId,
                                node,
                                completionClaim.Progress,
                                waitingWorkflow?.Name,
                                cancellationToken
                            );
                        }
                        catch (Exception telegramException) when (
                            WorkflowCancellationPolicy.ShouldPropagate(
                                telegramException,
                                cancellationToken))
                        {
                            await _linkQuotaService.ReleaseCompletionNotificationClaimAsync(
                                completionClaim.Token
                            );
                            throw;
                        }
                        catch (Exception telegramException)
                        {
                            await _linkQuotaService.ReleaseCompletionNotificationClaimAsync(
                                completionClaim.Token
                            );
                            onError?.Invoke(
                                telegramException,
                                $"Send all quotas completed Telegram notification failed: deviceId={deviceId}"
                            );
                        }
                    }

                    // Mọi thiết bị đều phải thể hiện đã đủ target. Claim phía trên
                    // chỉ dùng để giới hạn thông báo Telegram còn một lần.
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Đã hoàn thành toàn bộ quota trong ngày"
                    );

                    if (!config.AutoContinueNextDay ||
                        variables.TryGetValue("suppressWaitingWorkflowNextDay", out object? suppressValue) && suppressValue is true)
                        return;

                    // Giữ trạng thái chờ ngay khi đã đủ quota. Việc đưa thiết bị về Home
                    // chỉ là thao tác chuẩn bị và không được che mất trạng thái chờ ngày mới.
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Đang chờ sang ngày mới để tiếp tục chạy"
                    );

                    try
                    {
                        await AdbCommandService.ExecuteAdbAsync(
                            deviceId,
                            ["shell", "input", "keyevent", "KEYCODE_HOME"],
                            cancellationToken: cancellationToken
                        );
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception homeException)
                    {
                        onError?.Invoke(
                            homeException,
                            $"Return device to Home before waiting for next day failed: deviceId={deviceId}"
                        );
                    }

                    DateTime completedDate = DateTime.Now.Date;
                    if (waitingWorkflow != null)
                    {
                        Dictionary<string, object?> waitingVariables = new()
                        {
                            ["waitingWorkflowStopAfterDate"] = DateOnly.FromDateTime(completedDate).ToString("yyyy-MM-dd"),
                            ["suppressWaitingWorkflowNextDay"] = true
                        };
                        _workflowCancellationService.SetWaitingWorkflow(deviceId, waitingWorkflow.Name);
                        try
                        {
                            await RunSavedWorkflowAsync(
                                waitingWorkflow.Id, deviceId, waitingVariables,
                                randomDeviceInfoAsync, changeDeviceInfoAsync, onError,
                                onWarning, onStatusChanged, requireCompletionNode: false,
                                allowWorkflowCycle: true
                            );
                        }
                        finally
                        {
                            _workflowCancellationService.SetWaitingWorkflow(deviceId, null);
                        }
                        if (DateTime.Now.Date == completedDate)
                        {
                            await StatusNotifier.NotifyAsync(
                                onStatusChanged,
                                "Workflow chạy trong lúc chờ đã hoàn tất quota, tiếp tục chờ sang ngày mới"
                            );
                        }
                    }
                    while (DateTime.Now.Date == completedDate)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        await WaitForPendingAdbRestartAsync(
                            deviceId,
                            onStatusChanged,
                            cancellationToken
                        );
                        if (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId))
                        {
                            await StatusNotifier.NotifyAsync(
                                onStatusChanged,
                                "Đã dừng trong lúc chờ sang ngày mới"
                            );
                            return;
                        }

                        TimeSpan untilNextDay = completedDate.AddDays(1) - DateTime.Now;
                        TimeSpan waitTime = untilNextDay < TimeSpan.FromSeconds(30)
                            ? untilNextDay
                            : TimeSpan.FromSeconds(30);
                        if (waitTime > TimeSpan.Zero)
                            await Task.Delay(waitTime, cancellationToken);
                    }

                    consecutiveErrors = 0;
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Đã sang ngày mới, tiếp tục chạy vòng lặp"
                    );
                    continue;
                }

                try
                {
                _workflowCancellationService.SetCurrentCode(deviceId, reservation.Url);

                int position;
                int childWorkflowPosition;
                int cycleLength;
                string workflowId;
                string childWorkflowId;
                bool childWorkflowEnabled;
                bool isNamedCycleRuleActive = false;
                LinkQuotaService.ScheduledQuotaPlan activePlan;
                WorkflowCycleRule? activeTriggerRule;
                if (useLegacyConfig)
                {
                    WorkflowCycleLink? legacyLink = config.Links.FirstOrDefault(item =>
                        string.Equals(item.Url?.Trim(), reservation.Url, StringComparison.OrdinalIgnoreCase));
                    if (legacyLink == null)
                    {
                        await _linkQuotaService.ReleaseAsync(reservation.Token);
                        throw new Exception($"Không tìm thấy cấu hình cho code: {reservation.Url}");
                    }
                    cycleLength = Math.Max(1, legacyLink.CycleLength);
                    position = ((reservation.LinkSequence - 1) % cycleLength) + 1;
                    childWorkflowPosition = ((reservation.LinkSequence - 1) % cycleLength) + 1;
                    (workflowId, childWorkflowId) = ResolveScheduledWorkflowPair(legacyLink, position);
                    childWorkflowEnabled = legacyLink.EnableChildWorkflowTrigger;
                    activePlan = defaultPlan;
                    activeTriggerRule =
                        legacyLink.EnableChildWorkflowTrigger &&
                        !string.IsNullOrWhiteSpace(legacyLink.TriggerRule?.Positions)
                            ? legacyLink.TriggerRule
                            : null;
                }
                else
                {
                    cycleLength = Math.Max(1, schedule!.CycleLength);
                    position = ((reservation.LinkSequence - 1) % cycleLength) + 1;
                    childWorkflowPosition = ((reservation.LinkSequence - 1) % cycleLength) + 1;
                    WorkflowCycleRule? matchedRule = rules.FirstOrDefault(rule =>
                        WorkflowCycleRuntimePolicy.UseNamedRule(useNamedRules) &&
                        !IsAllCodesRule(rule) &&
                        string.Equals(rule.CodeValue!.Trim(), reservation.Url, StringComparison.OrdinalIgnoreCase) &&
                        ParsePositions(rule.Positions).Contains(position))
                        ?? rules.FirstOrDefault(rule =>
                            WorkflowCycleRuntimePolicy.UseNamedRule(useNamedRules) &&
                            IsAllCodesRule(rule) &&
                            ParsePositions(rule.Positions).Contains(position));
                    if (forceNamedRule && matchedRule == null)
                    {
                        matchedRule = rules
                            .Where(rule => IsAllCodesRule(rule) ||
                                string.Equals(rule.CodeValue!.Trim(), reservation.Url, StringComparison.OrdinalIgnoreCase))
                            .SelectMany(rule => ParsePositions(rule.Positions).Select(rulePosition => new
                            {
                                Rule = rule,
                                Distance = (rulePosition - position + cycleLength) % cycleLength
                            }))
                            .OrderBy(item => item.Distance)
                            .Select(item => item.Rule)
                            .FirstOrDefault();
                    }
                    isNamedCycleRuleActive = matchedRule != null;
                    workflowId = matchedRule?.WorkflowId?.Trim()
                        ?? config.DefaultWorkflowId?.Trim()
                        ?? string.Empty;
                    childWorkflowId = matchedRule == null
                        ? config.DefaultChildWorkflowId?.Trim() ?? string.Empty
                        : matchedRule.ChildWorkflowId?.Trim() ?? string.Empty;
                    childWorkflowEnabled = config.EnableChildWorkflowTrigger;
                    activePlan = plansByPosition.TryGetValue(position, out var scheduledPlan)
                        ? scheduledPlan
                        : defaultPlan;
                    if (useNamedRules && codePlans.TryGetValue((position, reservation.Url.ToUpperInvariant()), out var codePlan))
                        activePlan = codePlan;
                    activeTriggerRule = config.EnableChildWorkflowTrigger ? triggerRule : null;
                }
                if (!childWorkflowEnabled) childWorkflowId = string.Empty;
                _workflowCancellationService.SetNamedCycleRuleActive(
                    deviceId,
                    isNamedCycleRuleActive
                );
                if (string.IsNullOrWhiteSpace(workflowId))
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    throw new Exception($"Code {reservation.Url} chưa chọn workflow mặc định");
                }
                if (childWorkflowEnabled && string.IsNullOrWhiteSpace(childWorkflowId))
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    throw new Exception($"Workflow {workflowId} chưa chọn workflow con");
                }

                Dictionary<string, object?> childVariables = new()
                {
                    ["code"] = reservation.Url,
                    ["activitySourceDate"] = reservation.Date,
                    ["linkQuotaToken"] = reservation.Token,
                    ["linkRunNumber"] = reservation.LinkSequence,
                    ["linkQuotaTarget"] = reservation.Target,
                    ["linkQuotaConfiguredLinks"] = activePlan.ConfiguredLinks,
                    ["runType"] = reservation.RunType,
                    ["rootWorkflowName"] = variables.GetValueOrDefault("rootWorkflowName"),
                    ["cyclePosition"] = position,
                    ["canFallbackToDefaultWorkflow"] = isNamedCycleRuleActive,
                    ["deferLinkQuotaRelease"] = true,
                    ["reportedNodeErrors"] = reportedNodeErrors
                };

                HashSet<string> triggeredAfterWorkflows = new(StringComparer.OrdinalIgnoreCase);
                List<(
                    string WorkflowId,
                    Dictionary<string, object?> Variables
                )> queuedAfterWorkflows = new();
                bool completionNodeReached = false;
                async Task RunCurrentWorkflowAsync()
                {
                    await RunSavedWorkflowAsync(
                        workflowId, deviceId, childVariables, randomDeviceInfoAsync,
                        changeDeviceInfoAsync, onError, onWarning, onStatusChanged,
                        onNodeSucceeded: async completedNode =>
                        {
                            NodeBaseConfig? completedConfig =
                                WorkflowNodeConfigParser.Parse<NodeBaseConfig>(completedNode);
                            bool appliesToPosition =
                                activeTriggerRule == null ||
                                ParsePositions(activeTriggerRule.Positions).Contains(childWorkflowPosition);
                            if (
                                childWorkflowEnabled &&
                                appliesToPosition &&
                                completedConfig?.IsChildWorkflowTriggerNode == true
                            )
                            {
                                if (string.IsNullOrWhiteSpace(childWorkflowId)) return;

                                string afterId = childWorkflowId;
                                if (triggeredAfterWorkflows.Add(afterId))
                                {
                                    Dictionary<string, object?> triggerVariables =
                                        new(childVariables, childVariables.Comparer);
                                    // The reservation belongs to the parent workflow and must not be
                                    // completed or released by the child workflow.
                                    triggerVariables.Remove("linkQuotaToken");

                                    await RunSavedWorkflowAsync(
                                        afterId, deviceId, triggerVariables,
                                        randomDeviceInfoAsync, changeDeviceInfoAsync, onError,
                                        onWarning, onStatusChanged, requireCompletionNode: false
                                    );
                                    if (triggerVariables.ContainsKey(StopAllLoopsOnErrorKey))
                                        childVariables[StopAllLoopsOnErrorKey] = true;
                                    if (triggerVariables.Remove("restartWorkflowCycleRequested"))
                                        childVariables["restartWorkflowCycleRequested"] = true;
                                }
                            }
                        }
                    );
                }

                try
                {
                    await RunCurrentWorkflowAsync();
                }
                finally
                {
                    if (forceNamedRule) _namedCycleRunNow.Complete(deviceId);
                }

                if (childVariables.ContainsKey(StopAllLoopsOnErrorKey))
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    childVariables.Remove("linkQuotaToken");
                    throw new InvalidOperationException("Đã dừng toàn bộ vòng lặp vì node lỗi");
                }

                if (childVariables.Remove("runDefaultWorkflowOnNextCycle"))
                {
                    childVariables.Remove("restartWorkflowCycleRequested");
                    string defaultWorkflowId = config.DefaultWorkflowId?.Trim() ?? string.Empty;
                    string defaultChildWorkflowId = config.DefaultChildWorkflowId?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(defaultWorkflowId) ||
                        childWorkflowEnabled && string.IsNullOrWhiteSpace(defaultChildWorkflowId))
                    {
                        await _linkQuotaService.ReleaseAsync(reservation.Token);
                        throw new Exception("Thiếu flow mặc định để chạy sau khi lấy số lỗi");
                    }

                    try
                    {
                        reservation = await _linkQuotaService.SwitchReservationToDefaultAsync(
                            reservation.Token, defaultPlan);
                    }
                    catch
                    {
                        await _linkQuotaService.ReleaseAsync(reservation.Token);
                        throw;
                    }

                    workflowId = defaultWorkflowId;
                    childWorkflowId = defaultChildWorkflowId;
                    activePlan = defaultPlan;
                    isNamedCycleRuleActive = false;
                    _workflowCancellationService.SetNamedCycleRuleActive(deviceId, false);
                    triggeredAfterWorkflows.Clear();
                    queuedAfterWorkflows.Clear();
                    childVariables = new Dictionary<string, object?>
                    {
                        ["code"] = reservation.Url,
                        ["activitySourceDate"] = reservation.Date,
                        ["linkQuotaToken"] = reservation.Token,
                        ["linkRunNumber"] = reservation.LinkSequence,
                        ["linkQuotaTarget"] = reservation.Target,
                        ["linkQuotaConfiguredLinks"] = defaultPlan.ConfiguredLinks,
                        ["runType"] = reservation.RunType,
                        ["rootWorkflowName"] = variables.GetValueOrDefault("rootWorkflowName"),
                        ["cyclePosition"] = position,
                        ["canFallbackToDefaultWorkflow"] = false,
                        ["deferLinkQuotaRelease"] = true,
                        ["reportedNodeErrors"] = reportedNodeErrors
                    };
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Lấy số lỗi, chạy lại lượt từ đầu bằng flow mặc định"
                    );
                    await RunCurrentWorkflowAsync();
                }

                if (childVariables.Remove("restartWorkflowCycleRequested"))
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    childVariables.Remove("linkQuotaToken");
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        "Phát hiện lỗi mạng, bắt đầu lượt vòng lặp mới"
                    );
                    continue;
                }

                completionNodeReached =
                    childVariables.TryGetValue("cycleCompleted", out object? completedValue) &&
                    completedValue is true;
                bool hasChildWorkflowTriggerNode =
                    childVariables.Remove("hasChildWorkflowTriggerNode", out object? triggerNodeValue) &&
                    triggerNodeValue is true;
                bool childWorkflowAppliesToPosition =
                    activeTriggerRule == null ||
                    ParsePositions(activeTriggerRule.Positions).Contains(childWorkflowPosition);

                if (
                    childWorkflowEnabled &&
                    childWorkflowAppliesToPosition &&
                    !hasChildWorkflowTriggerNode &&
                    triggeredAfterWorkflows.Add(childWorkflowId)
                )
                {
                    queuedAfterWorkflows.Add((
                        childWorkflowId,
                        new Dictionary<string, object?>(childVariables, childVariables.Comparer)
                    ));
                }
                bool hasReservationToken = childVariables.ContainsKey("linkQuotaToken");
                bool quotaCompleted = useLegacyConfig
                    ? hasReservationToken || childVariables.ContainsKey("linkQuotaCurrent")
                    : reservation.RunType == "no_reg"
                        ? hasReservationToken
                        : !hasReservationToken && childVariables.ContainsKey("linkQuotaCurrent");

                // A node without RetryUntilSuccess is allowed to fail once and
                // continue along the workflow. Do not replay the entire saved
                // workflow merely because it recorded such an error; reaching
                // the completion node and completing quota means this cycle is
                // finished. Explicit node retry/restart behavior is handled by
                // RunNodeSafeAsync and restartWorkflowCycleRequested.
                if (!completionNodeReached || !quotaCompleted)
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    childVariables.Remove("linkQuotaToken");
                    consecutiveErrors++;
                    string failedNode = childVariables.TryGetValue("lastFailedNodeAction", out object? failedAction)
                        ? failedAction?.ToString() ?? "Không xác định"
                        : "Không xác định";
                    string failedNodeType = childVariables.TryGetValue("lastFailedNodeType", out object? failedType)
                        ? failedType?.ToString() ?? "không xác định"
                        : "không xác định";
                    string failedMessage = childVariables.TryGetValue("lastWorkflowNodeError", out object? lastError)
                        ? lastError?.ToString() ?? "Workflow chưa đi tới node chốt lượt"
                        : "Workflow chưa đi tới node chốt lượt";
                    consecutiveErrorDetails.Add(
                        $"Lượt lỗi {consecutiveErrors}: {failedNode} ({failedNodeType}) - {failedMessage}"
                    );
                    if (consecutiveErrors >= maxErrors)
                    {
                        string errorDetails = string.Join(Environment.NewLine, consecutiveErrorDetails);
                        Exception cycleException = new(
                            $"Dừng vòng lặp sau {maxErrors} lượt lỗi liên tiếp trên device {deviceId}." +
                            Environment.NewLine +
                            "Chi tiết các lượt lỗi:" + Environment.NewLine +
                            errorDetails
                        );

                        if (configWrapper?.NotifyTelegramOnError == true)
                        {
                            try
                            {
                                Dictionary<string, object?> notificationVariables = new()
                                {
                                    ["code"] = reservation.Url,
                                    ["workflowName"] = variables.GetValueOrDefault("workflowName"),
                                    ["rootWorkflowName"] = variables.GetValueOrDefault("rootWorkflowName")
                                };
                                await _telegramNotificationService.SendNodeErrorAsync(
                                    deviceId,
                                    node,
                                    cycleException,
                                    notificationVariables,
                                    cancellationToken
                                );
                            }
                            catch (Exception telegramException) when (
                                WorkflowCancellationPolicy.ShouldPropagate(
                                    telegramException,
                                    cancellationToken))
                            {
                                throw;
                            }
                            catch (Exception telegramException)
                            {
                                onError?.Invoke(
                                    telegramException,
                                    $"Send workflow cycle Telegram error notification failed: deviceId={deviceId}"
                                );
                            }
                        }

                        double restartDelayMinutes = Math.Max(
                            0,
                            config.ErrorRestartDelayMinutes
                        );
                        if (!config.AutoRestartAfterErrors)
                            throw cycleException;

                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            $"Đã lỗi {maxErrors} lượt liên tiếp, chờ " +
                            $"{restartDelayMinutes:0.##} phút để chạy lại vòng lặp"
                        );
                        if (restartDelayMinutes > 0)
                        {
                            await Task.Delay(
                                TimeSpan.FromMinutes(restartDelayMinutes),
                                cancellationToken
                            );
                        }

                        consecutiveErrors = 0;
                        consecutiveErrorDetails.Clear();
                        reportedNodeErrors.Clear();
                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            "Đã hết thời gian chờ, tiếp tục chạy vòng lặp"
                        );
                    }
                    continue;
                }

                int activeLinkSavedCount = 0;
                if (
                    (useLegacyConfig || reservation.RunType == "no_reg") &&
                    childVariables.TryGetValue("linkQuotaToken", out object? tokenValue)
                )
                {
                    activeLinkSavedCount = await _linkQuotaService.CompleteCycleAsync(
                        tokenValue?.ToString() ?? string.Empty
                    );
                    childVariables.Remove("linkQuotaToken");
                }
                else if (
                    childVariables.TryGetValue("linkQuotaCurrent", out object? currentValue) &&
                    currentValue is int current
                )
                {
                    activeLinkSavedCount = current;
                }
                bool noRegLinkTargetCompleted =
                    reservation.RunType == "no_reg" &&
                    activeLinkSavedCount >= reservation.Target;

                int telegramProgressInterval = Math.Max(0, config.TelegramProgressInterval);
                if (
                    telegramProgressInterval > 0 &&
                    activeLinkSavedCount > 0 &&
                    activeLinkSavedCount % telegramProgressInterval == 0
                )
                {
                    try
                    {
                        List<LinkQuotaService.ProgressSnapshot> progress =
                            await _linkQuotaService.GetProgressAsync(
                                activePlan.ConfiguredLinks,
                                reservation.RunType
                            );
                        await _telegramNotificationService.SendCycleProgressAsync(
                            deviceId,
                            node,
                            reservation.Url,
                            progress,
                            telegramProgressInterval,
                            childVariables.TryGetValue("cycleProviderNames", out object? providerNamesValue) &&
                                providerNamesValue is List<string> providerNames
                                ? providerNames
                                : Array.Empty<string>(),
                            reservation.RunType,
                            cancellationToken
                        );
                    }
                    catch (Exception telegramException) when (
                        WorkflowCancellationPolicy.ShouldPropagate(
                            telegramException,
                            cancellationToken))
                    {
                        throw;
                    }
                    catch (Exception telegramException)
                    {
                        onError?.Invoke(
                            telegramException,
                            $"Send workflow cycle progress notification failed: deviceId={deviceId}"
                        );
                    }
                }

                consecutiveErrors = 0;
                consecutiveErrorDetails.Clear();

                // Without an explicit trigger node, run the configured child workflow after
                // the parent workflow has fully ended.
                foreach ((string afterWorkflowId, Dictionary<string, object?> afterWorkflowVariables)
                    in queuedAfterWorkflows)
                {
                    // The reservation belongs to the main workflow and has already been
                    // completed above. It must not be reused by the triggered workflow.
                    afterWorkflowVariables.Remove("linkQuotaToken");

                    await RunSavedWorkflowAsync(
                        afterWorkflowId, deviceId, afterWorkflowVariables,
                        randomDeviceInfoAsync, changeDeviceInfoAsync, onError, onWarning,
                        onStatusChanged, requireCompletionNode: false
                    );
                    if (afterWorkflowVariables.ContainsKey(StopAllLoopsOnErrorKey))
                        throw new InvalidOperationException("Đã dừng toàn bộ vòng lặp vì node lỗi");
                    if (afterWorkflowVariables.Remove("restartWorkflowCycleRequested"))
                    {
                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            "Luồng con lỗi, bắt đầu lượt vòng lặp mới"
                        );
                        break;
                    }
                }

                _workflowCancellationService.SetNamedCycleRuleActive(deviceId, false);

                string cycleActionText = string.IsNullOrWhiteSpace(node.ActionText)
                    ? "Vòng lặp"
                    : node.ActionText.Trim();
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    AppendWorkflowContext(
                        $"{cycleActionText} - Hoàn thành lượt {position} / {cycleLength} thành công",
                        childVariables
                    )
                );

                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"Tiến độ vòng lặp - Đã chạy: {position} / {cycleLength}"
                );

                if (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId))
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Đã dừng sau khi hoàn tất lượt hiện tại - Đã chạy: {position} / {cycleLength}"
                    );
                    return;
                }

                await WaitForPendingAdbRestartAsync(
                    deviceId,
                    onStatusChanged,
                    cancellationToken
                );

                // RunSavedWorkflowAsync only returns after the main child workflow and every
                // workflow triggered by onNodeSucceeded have completed. Keep the inter-cycle
                // delay here so the next reservation cannot start while child work is pending.
                double delayBetweenCyclesSeconds = Math.Max(0, config.DelayBetweenCyclesSeconds);
                // Once a No Reg link reaches its target, re-check the schedule immediately.
                // This lets the final cycle publish the next-day waiting status without being
                // hidden behind the normal delay between cycles.
                if (delayBetweenCyclesSeconds > 0 && !noRegLinkTargetCompleted)
                    await Task.Delay(TimeSpan.FromSeconds(delayBetweenCyclesSeconds), cancellationToken);

                }
                finally
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    _workflowCancellationService.SetNamedCycleRuleActive(deviceId, false);
                }

            }

            throw new Exception($"Dừng vòng lặp sau {maxErrors} lượt lỗi liên tiếp trên device {deviceId}");
        }

        private async Task WaitForPendingAdbRestartAsync(
            string deviceId,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            if (!_adbRestartCoordinator.IsPending) return;

            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                "ADB unauthorized - đã hoàn tất lượt, đang chờ reset ADB chung"
            );
            await _adbRestartCoordinator.WaitAtCycleBoundaryAsync(
                deviceId,
                cancellationToken
            );
            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                "ADB đã reset xong, tiếp tục vòng lặp"
            );
        }

        private async Task<bool> RunSavedWorkflowAsync(
            string workflowId,
            string deviceId,
            Dictionary<string, object?> variables,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            bool requireCompletionNode = true,
            Func<WorkflowNodeRequest, Task>? onNodeSucceeded = null,
            bool allowWorkflowCycle = false
        )
        {
            WorkflowFileItem? workflow = await _workflowSqliteService.GetByIdAsync(workflowId);
            if (workflow == null) throw new Exception($"Không tìm thấy workflow con: {workflowId}");
            if (!allowWorkflowCycle && workflow.Nodes.Any(item =>
                item.Type.Equals("workflow_cycle", StringComparison.OrdinalIgnoreCase)))
                throw new Exception("Workflow con không được chứa node vòng lặp");
            int childWorkflowTriggerNodeCount = workflow.Nodes.Count(item =>
                !item.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase) &&
                WorkflowNodeConfigParser.Parse<NodeBaseConfig>(item)?.IsChildWorkflowTriggerNode == true);
            if (childWorkflowTriggerNodeCount > 1)
                throw new Exception($"Workflow {workflow.Name} chỉ được có một Node làm mốc chạy luồng con");
            variables["hasChildWorkflowTriggerNode"] = childWorkflowTriggerNodeCount == 1;
            if (requireCompletionNode)
            {
                int completionNodeCount = workflow.Nodes.Count(item =>
                    !item.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase) &&
                    WorkflowNodeConfigParser.Parse<NodeBaseConfig>(item)?.IsCycleCompletionNode == true);
                if (completionNodeCount > 1)
                    throw new Exception($"Workflow con {workflow.Name} chỉ được có một Node hoàn thành lượt");
                variables["useParentEndAsCycleCompletion"] = completionNodeCount == 0;
                variables.Remove("cycleCompleted");
            }
            WorkflowNodeRequest? start = workflow.Nodes.FirstOrDefault(item =>
                item.Type.Equals("start", StringComparison.OrdinalIgnoreCase));
            if (start == null) throw new Exception($"Workflow con {workflow.Name} không có node Start");

            variables.Remove("workflowRunSucceeded");
            async Task HandleNodeSucceededAsync(WorkflowNodeRequest completedNode)
            {
                if (requireCompletionNode)
                {
                    NodeBaseConfig? completedConfig =
                        WorkflowNodeConfigParser.Parse<NodeBaseConfig>(completedNode);
                    bool useEndAsCompletion =
                        variables.TryGetValue("useParentEndAsCycleCompletion", out object? fallbackValue) &&
                        fallbackValue is true;
                    bool completesCycle =
                        completedConfig?.IsCycleCompletionNode == true ||
                        (useEndAsCompletion && completedNode.Type.Equals("end", StringComparison.OrdinalIgnoreCase));
                    if (completesCycle)
                        variables["cycleCompleted"] = true;
                }

                if (onNodeSucceeded != null)
                    await onNodeSucceeded(completedNode);
            }

            bool hadParentWorkflowName = variables.TryGetValue("workflowName", out object? parentWorkflowName);
            bool hadParentWorkflowId = variables.TryGetValue("__currentWorkflowId", out object? parentWorkflowId);
            variables["workflowName"] = workflow.Name;
            variables["__currentWorkflowId"] = workflowId;
            object childResult;
            try
            {
                childResult = await RunDeviceWorkflowAsync(
                    deviceId, start, BuildNodeDictionary(workflow.Nodes),
                    BuildEdgesBySourceDictionary(workflow.Edges), randomDeviceInfoAsync,
                    changeDeviceInfoAsync, onError, onWarning, onStatusChanged, variables,
                    HandleNodeSucceededAsync
                );
                if (childResult.GetType().GetProperty("stopped")?.GetValue(childResult) is true)
                    throw new OperationCanceledException(_workflowCancellationService.GetToken(deviceId));
                _workflowCancellationService.GetToken(deviceId).ThrowIfCancellationRequested();
            }
            finally
            {
                if (hadParentWorkflowName) variables["workflowName"] = parentWorkflowName;
                else variables.Remove("workflowName");
                if (hadParentWorkflowId) variables["__currentWorkflowId"] = parentWorkflowId;
                else variables.Remove("__currentWorkflowId");
            }
            if (variables.Remove("stopWorkflowImmediately", out object? stopReason))
                throw new WorkflowImmediateStopException(
                    stopReason?.ToString() ?? "Workflow đã dừng do thiết bị ADB offline"
                );
            bool workflowRunSucceeded =
                variables.TryGetValue("workflowRunSucceeded", out object? succeededValue) &&
                succeededValue is true;
            bool fatalError = childResult.GetType().GetProperty("fatalError")?.GetValue(childResult) is true;
            bool failedJoin = childResult.GetType().GetProperty("stoppedByFailedJoin")?.GetValue(childResult) is true;
            variables.Remove("workflowRunSucceeded");
            // Khi workflow có node chốt lượt, việc node đó chạy thành công là kết quả
            // cuối cùng của lượt. Các lỗi trước đó có thể thuộc nhánh xử lý/retry nhưng
            // không được làm tăng bộ đếm lỗi liên tiếp sau khi lượt đã được chốt.
            return requireCompletionNode
                ? !fatalError && !failedJoin && variables.ContainsKey("cycleCompleted")
                : workflowRunSucceeded;
        }

        private static (string WorkflowId, string ChildWorkflowId) ResolveScheduledWorkflowPair(
            WorkflowCycleLink link,
            int position
        )
        {
            WorkflowCycleRule? matched = link.Rules.FirstOrDefault(rule =>
                ParsePositions(rule.Positions).Contains(position));

            return (
                matched?.WorkflowId?.Trim() ?? link.DefaultWorkflowId?.Trim() ?? string.Empty,
                matched == null
                    ? link.DefaultChildWorkflowId?.Trim() ?? string.Empty
                    : matched.ChildWorkflowId?.Trim() ?? string.Empty
            );
        }

        private static bool IsAllCodesRule(WorkflowCycleRule rule) =>
            string.IsNullOrWhiteSpace(rule.CodeValue) || rule.CodeValue == "__all_codes__";

        private static List<WorkflowCycleRule> ResolveScheduleRules(
            IEnumerable<WorkflowCycleRule> rules,
            ScheduleConfig schedule
        )
        {
            return rules.Select(rule =>
            {
                ScheduleGroup? group = schedule.Groups.FirstOrDefault(item =>
                    string.Equals(item.Id, rule.ScheduleGroupId, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(rule.ScheduleGroupId) && group == null)
                    throw new Exception($"Tên lượt đã chọn không còn tồn tại trong mẫu {schedule.Name}");
                return new WorkflowCycleRule
                {
                    Enabled = rule.Enabled,
                    ScheduleGroupId = rule.ScheduleGroupId,
                    Positions = group?.Positions ?? rule.Positions,
                    RunType = NormalizeRunType(rule.RunType),
                    CodeConfigId = rule.CodeConfigId,
                    CodeValue = rule.CodeValue,
                    WorkflowId = rule.WorkflowId,
                    ChildWorkflowId = rule.ChildWorkflowId,
                    TriggerNodeType = rule.TriggerNodeType
                };
            }).ToList();
        }

        private static WorkflowCycleRule? ResolveScheduleRule(
            WorkflowCycleRule? rule,
            ScheduleConfig schedule
        )
        {
            if (rule == null || string.IsNullOrWhiteSpace(rule.ScheduleGroupId)) return null;

            ScheduleGroup? group = schedule.Groups.FirstOrDefault(item =>
                string.Equals(item.Id, rule.ScheduleGroupId, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(rule.ScheduleGroupId) && group == null)
            {
                throw new Exception($"Tên lượt đã chọn không còn tồn tại trong mẫu {schedule.Name}");
            }

            return new WorkflowCycleRule
            {
                ScheduleGroupId = rule.ScheduleGroupId,
                Positions = group?.Positions ?? rule.Positions
            };
        }

        private static HashSet<int> ParsePositions(string? positions)
        {
            HashSet<int> result = new();
            foreach (string value in (positions ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string[] range = value.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (range.Length == 1 && int.TryParse(range[0], out int number) && number > 0)
                    result.Add(number);
                else if (range.Length == 2 && int.TryParse(range[0], out int start) && int.TryParse(range[1], out int end))
                    for (int current = Math.Max(1, start); current <= end; current++) result.Add(current);
            }
            return result;
        }

        private static string NormalizeRunType(string? runType) =>
            string.Equals(runType?.Trim(), "no_reg", StringComparison.OrdinalIgnoreCase)
                ? "no_reg"
                : "reg";

        private async Task RunRepeatRecaptchaNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            RepeatRecaptchaConfig? config = WorkflowNodeConfigParser
                .Parse<RepeatRecaptchaConfigWrapper>(node)?.RepeatRecaptcha;
            if (config == null || string.IsNullOrWhiteSpace(config.WorkflowId) ||
                string.IsNullOrWhiteSpace(config.StopBy) ||
                string.IsNullOrWhiteSpace(config.StopValue) ||
                config.MaxAttempts is < 1 or > 100)
                throw new InvalidOperationException("Vòng lặp flow phụ thiếu cấu hình hợp lệ");

            string workflowId = config.WorkflowId.Trim();
            bool stopOnText = config.StopBy.Equals(
                "variableNotEmpty", StringComparison.OrdinalIgnoreCase);
            string stopValue = config.StopValue.Trim();
            const string stackKey = "repeatRecaptchaActiveIds";
            HashSet<string> active = variables.TryGetValue(stackKey, out object? value) &&
                value is HashSet<string> previous
                    ? previous
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!active.Add(workflowId))
                throw new InvalidOperationException("Flow phụ gọi lại chính nó trong vòng lặp");
            variables[stackKey] = active;

            try
            {
                for (int attempt = 1; attempt <= config.MaxAttempts; attempt++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Lặp reCAPTCHA - bắt đầu lượt {attempt}/{config.MaxAttempts}"
                    );
                    if (stopOnText) variables.Remove(stopValue);
                    bool childSucceeded = await RunSavedWorkflowAsync(
                        workflowId, deviceId, variables, randomDeviceInfoAsync,
                        changeDeviceInfoAsync, onError, onWarning, onStatusChanged,
                        requireCompletionNode: false
                    );
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Lặp reCAPTCHA - lượt {attempt}/{config.MaxAttempts} " +
                        (childSucceeded ? "đang kiểm tra kết quả" :
                            attempt < config.MaxAttempts ? "thất bại, chuẩn bị thử lại" : "thất bại") +
                        (_workflowCancellationService.ShouldStopAfterCurrentCycle(deviceId)
                            ? " (sẽ dừng sau lượt hiện tại)"
                            : string.Empty)
                    );
                    if (variables.Remove(StopAllLoopsOnErrorKey))
                        throw new InvalidOperationException("Đã dừng toàn bộ Lặp ReCatpcha vì node con lỗi");
                    // A failed child attempt belongs to this loop, not to an outer workflow cycle.
                    variables.Remove("restartWorkflowCycleRequested");
                    variables.Remove("restartWorkflowCycle");
                    if (stopOnText)
                    {
                        if (variables.TryGetValue(stopValue, out object? textValue) &&
                            !string.IsNullOrWhiteSpace(textValue?.ToString())) return;
                    }
                    else
                    {
                        ElementBounds? stopElement;
                        try
                        {
                            stopElement = await WorkflowElementHelper.FindElementAsync(
                                deviceId, config.StopBy.Trim(), stopValue,
                                2, false, 1, cancellationToken
                            );
                        }
                        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
                        {
                            stopElement = null;
                        }
                        if (childSucceeded && stopElement != null) return;
                    }

                    if (attempt < config.MaxAttempts)
                    {
                        if (config.PressBackBeforeRetry)
                        {
                            AdbService.ShellNoReturn(deviceId, "input keyevent 4");
                        }
                        else if (!string.IsNullOrWhiteSpace(config.RetryClickBy) &&
                            !string.IsNullOrWhiteSpace(config.RetryClickValue))
                        {
                            ElementBounds? retryButton = await WorkflowElementHelper.FindElementAsync(
                                deviceId, config.RetryClickBy.Trim(), config.RetryClickValue.Trim(),
                                3, false, 1, cancellationToken
                            );
                            if (retryButton == null)
                                throw new InvalidOperationException(
                                    $"Không tìm thấy nút lùi: {config.RetryClickBy}={config.RetryClickValue}");
                            AdbService.Tap(deviceId, retryButton.CenterX, retryButton.CenterY);
                        }
                    }

                    if (attempt < config.MaxAttempts && config.DelayBetweenAttemptsSeconds > 0)
                        await Task.Delay(
                            TimeSpan.FromSeconds(Math.Clamp(config.DelayBetweenAttemptsSeconds, 0, 300)),
                            cancellationToken
                        );
                }
            }
            finally
            {
                active.Remove(workflowId);
                if (active.Count == 0) variables.Remove(stackKey);
            }

            throw new TimeoutException($"Flow phụ không đạt điều kiện dừng sau {config.MaxAttempts} lượt");
        }

        private async Task RunJoinedFlowsAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken,
            Func<WorkflowNodeRequest, Task>? onNodeSucceeded)
        {
            List<string>? workflowIds = WorkflowNodeConfigParser.Parse<JoinFlowConfigWrapper>(node)?
                .JoinFlow?.WorkflowIds;
            if (workflowIds == null || workflowIds.Count == 0 ||
                workflowIds.Count > 20 || workflowIds.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Nối Flow cần chọn từ 1 đến 20 flow hợp lệ");

            const string stackKey = "__activeJoinedFlowIds";
            HashSet<string> active = variables.TryGetValue(stackKey, out object? stackValue) &&
                stackValue is HashSet<string> existing
                ? existing
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            variables[stackKey] = active;
            WorkflowNodeRequest? joinedCompletionNode = null;
            bool joinedHasChildTrigger = false;
            try
            {
                for (int index = 0; index < workflowIds.Count; index++)
                {
                    string workflowId = workflowIds[index];
                    cancellationToken.ThrowIfCancellationRequested();
                    if (string.Equals(variables.GetValueOrDefault("__currentWorkflowId")?.ToString(),
                        workflowId, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"Flow {workflowId} không thể nối chính nó");
                    if (!active.Add(workflowId))
                        throw new InvalidOperationException($"Nối Flow bị gọi vòng lặp tại flow {workflowId}");
                    bool hadTriggerFlag = variables.TryGetValue("hasChildWorkflowTriggerNode", out object? triggerFlag);
                    // Each saved flow owns these markers while it runs. Restore the
                    // enclosing cycle's markers before moving to the next flow.
                    bool hadCompletionFlag = variables.TryGetValue("cycleCompleted", out object? completionFlag);
                    bool hadEndFallback = variables.TryGetValue("useParentEndAsCycleCompletion", out object? endFallback);
                    try
                    {
                        variables.Remove("lastWorkflowNodeError");
                        variables.Remove("lastFailedNodeAction");
                        variables.Remove("lastFailedNodeType");
                        variables.Remove("lastFailedNodeId");
                        WorkflowFileItem? selectedWorkflow = await _workflowSqliteService.GetByIdAsync(workflowId);
                        if (selectedWorkflow == null)
                            throw new InvalidOperationException($"Không tìm thấy flow được nối: {workflowId}");
                        string joinedFlowName = selectedWorkflow.Name;
                        await StatusNotifier.NotifyAsync(onStatusChanged,
                            $"Nối Flow - chạy {joinedFlowName} ({index + 1}/{workflowIds.Count})");
                        bool succeeded = await RunSavedWorkflowAsync(workflowId, deviceId, variables,
                            randomDeviceInfoAsync, changeDeviceInfoAsync, onError, onWarning,
                            onStatusChanged,
                            onNodeSucceeded: onNodeSucceeded == null ? null : async completedNode =>
                            {
                                NodeBaseConfig? completedConfig =
                                    WorkflowNodeConfigParser.Parse<NodeBaseConfig>(completedNode);
                                if (completedConfig?.IsCycleCompletionNode == true)
                                    joinedCompletionNode = completedNode;
                                if (completedConfig?.IsChildWorkflowTriggerNode == true)
                                    await onNodeSucceeded(completedNode);
                            });
                        if (variables.ContainsKey(StopAllLoopsOnErrorKey))
                            throw new InvalidOperationException($"Flow được nối {joinedFlowName} yêu cầu dừng toàn bộ vòng lặp");
                        if (variables.ContainsKey("restartWorkflowCycleRequested"))
                            throw new InvalidOperationException($"Flow được nối {joinedFlowName} yêu cầu chạy lượt mới");
                        if (!succeeded)
                        {
                            string failedAction = variables.GetValueOrDefault("lastFailedNodeAction")?.ToString()
                                ?? "chưa đến bước hoàn thành";
                            string failedReason = variables.GetValueOrDefault("lastWorkflowNodeError")?.ToString()
                                ?? "flow chưa hoàn thành";
                            throw new InvalidOperationException(
                                $"Flow được nối {joinedFlowName} thất bại tại {failedAction}: {failedReason}");
                        }
                        await StatusNotifier.NotifyAsync(onStatusChanged,
                            $"Nối Flow - hoàn thành {joinedFlowName} ({index + 1}/{workflowIds.Count})");
                        if (variables.TryGetValue("workflowQuotaCompleted", out object? quotaCompleted) &&
                            quotaCompleted is true)
                            break;
                    }
                    catch (WorkflowImmediateStopException exception)
                    {
                        variables["stopWorkflowImmediately"] = exception.Message;
                        throw;
                    }
                    finally
                    {
                        joinedHasChildTrigger |= variables.GetValueOrDefault("hasChildWorkflowTriggerNode") is true;
                        active.Remove(workflowId);
                        if (hadTriggerFlag) variables["hasChildWorkflowTriggerNode"] = triggerFlag;
                        else variables.Remove("hasChildWorkflowTriggerNode");
                        if (hadCompletionFlag) variables["cycleCompleted"] = completionFlag;
                        else variables.Remove("cycleCompleted");
                        if (hadEndFallback) variables["useParentEndAsCycleCompletion"] = endFallback;
                        else variables.Remove("useParentEndAsCycleCompletion");
                    }
                }
                if (joinedHasChildTrigger)
                    variables["hasChildWorkflowTriggerNode"] = true;
                if (joinedCompletionNode != null && onNodeSucceeded != null)
                    await onNodeSucceeded(joinedCompletionNode);
            }
            finally
            {
                if (active.Count == 0) variables.Remove(stackKey);
            }
        }

        private async Task<bool> RunNodeSafeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            List<object> errors,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged = null,
            Func<WorkflowNodeRequest, Task>? onNodeSucceeded = null
        )
        {
            string actionText =
                node.ActionText.Trim();
            NodeBaseConfig? config =
                node.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase)
                    ? new NodeBaseConfig()
                    : WorkflowNodeConfigParser.Parse<NodeBaseConfig>(node);
            CancellationToken cancellationToken =
                _workflowCancellationService.GetToken(deviceId);
            bool finishBeforeStopping = string.Equals(
                node.Type,
                "change_phone",
                StringComparison.OrdinalIgnoreCase
            );
            int changePhoneOfflineFailures = 0;

            if (!finishBeforeStopping && config?.CheckOnlineFromThisNode == true)
                variables["checkDeviceOnline"] = true;

            if (variables.TryGetValue("checkDeviceOnline", out object? checkOnlineValue) &&
                checkOnlineValue is true &&
                !finishBeforeStopping &&
                !IsDeviceReady(deviceId) &&
                !ShouldExecutorHandleRecovery(deviceId, node))
            {
                await WaitForDeviceReadyAsync(
                    deviceId,
                    node,
                    actionText,
                    adbInterrupted: false,
                    onError,
                    onStatusChanged,
                    cancellationToken
                );
            }

            while (true)
            {
                bool adbOffline = AdbService.IsDeviceAdbOffline(deviceId);
                ChangePhoneOfflineRetryDecision offlineDecision =
                    ChangePhoneOfflineRetryPolicy.Evaluate(
                        node.Type,
                        config?.RetryUntilSuccess == true,
                        adbOffline,
                        changePhoneOfflineFailures + 1
                    );
                if (offlineDecision.Applies)
                {
                    changePhoneOfflineFailures++;
                    Exception offlineException = new(offlineDecision.Message);
                    onError?.Invoke(
                        offlineException,
                        $"Change phone ADB offline: deviceId={deviceId}, attempt={changePhoneOfflineFailures}/3"
                    );
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"{actionText} - ADB offline ({changePhoneOfflineFailures}/3)",
                        offlineDecision.Message
                    );

                    if (config?.NotifyTelegramOnError == true)
                    {
                        try
                        {
                            await _telegramNotificationService.SendNodeErrorAsync(
                                deviceId,
                                node,
                                offlineException,
                                variables,
                                cancellationToken
                            );
                        }
                        catch (Exception telegramException) when (
                            WorkflowCancellationPolicy.ShouldPropagate(
                                telegramException,
                                cancellationToken))
                        {
                            throw;
                        }
                        catch (Exception telegramException)
                        {
                            onError?.Invoke(
                                telegramException,
                                $"Send change phone offline Telegram notification failed: deviceId={deviceId}, nodeId={node.Id}"
                            );
                        }
                    }

                    if (offlineDecision.ShouldRetry)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                        continue;
                    }

                    errors.Add(new
                    {
                        nodeId = node.Id,
                        nodeType = node.Type,
                        actionText,
                        message = offlineDecision.Message
                    });
                    variables["lastWorkflowNodeError"] = offlineDecision.Message;
                    variables["lastFailedNodeAction"] = actionText;
                    variables["lastFailedNodeType"] = node.Type;
                    variables["lastFailedNodeId"] = node.Id;
                    variables["stopWorkflowImmediately"] = offlineDecision.Message;
                    return false;
                }

                changePhoneOfflineFailures = 0;
                try
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        actionText
                    );

                    await RunNodeDelayAsync(
                        node,
                        actionText,
                        onStatusChanged,
                        cancellationToken
                    );

                    if (node.Type.Equals("repeat_recaptcha", StringComparison.OrdinalIgnoreCase))
                    {
                        await RunRepeatRecaptchaNodeAsync(
                            deviceId, node, variables, randomDeviceInfoAsync,
                            changeDeviceInfoAsync, onError, onWarning,
                            onStatusChanged, cancellationToken
                        );
                    }
                    else if (node.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase))
                    {
                        await RunJoinedFlowsAsync(deviceId, node, variables,
                            randomDeviceInfoAsync, changeDeviceInfoAsync, onError, onWarning,
                            onStatusChanged, cancellationToken, onNodeSucceeded);
                    }
                    else await _workflowNodeExecutor.ExecuteAsync(
                        deviceId,
                        node,
                        variables,
                        randomDeviceInfoAsync,
                        changeDeviceInfoAsync,
                        onWarning,
                        onStatusChanged,
                        // Changing device identity is a multi-step operation that
                        // must not be interrupted halfway. An immediate stop is
                        // observed by the workflow immediately after it finishes.
                        finishBeforeStopping
                            ? CancellationToken.None
                            : cancellationToken
                    );

                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"{actionText} thành công"
                    );

                    if (variables.TryGetValue("reportedNodeErrors", out object? reportedValue) &&
                        reportedValue is Dictionary<string, string> reportedErrors)
                    {
                        reportedErrors.Remove(node.Id);
                    }

                    return true;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    if (finishBeforeStopping && cancellationToken.IsCancellationRequested)
                        throw new OperationCanceledException(cancellationToken);

                    if (
                        finishBeforeStopping &&
                        (exception.Message.Contains("Không xác định được thiết bị", StringComparison.OrdinalIgnoreCase) ||
                         exception.Message.Contains("Không tìm thấy thiết bị", StringComparison.OrdinalIgnoreCase)) &&
                        !AdbService.IsDeviceConnected(deviceId)
                    )
                    {
                        continue;
                    }

                    if (exception is not WorkflowImmediateStopException && IsAdbConnectionFailure(exception))
                    {
                        await WaitForDeviceReadyAsync(
                            deviceId,
                            node,
                            actionText,
                            adbInterrupted: true,
                            onError,
                            onStatusChanged,
                            cancellationToken
                        );
                        continue;
                    }

                    onError?.Invoke(
                        exception,
                        $"Run node failed but continue: " +
                        $"deviceId={deviceId}, " +
                        $"nodeId={node.Id}, " +
                        $"type={node.Type}"
                    );

                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"{actionText} thất bại",
                        exception.Message
                    );

                    Dictionary<string, string> reportedErrors;
                    if (variables.TryGetValue("reportedNodeErrors", out object? reportedValue) &&
                        reportedValue is Dictionary<string, string> existingReportedErrors)
                    {
                        reportedErrors = existingReportedErrors;
                    }
                    else
                    {
                        reportedErrors = new(StringComparer.OrdinalIgnoreCase);
                        variables["reportedNodeErrors"] = reportedErrors;
                    }

                    bool isDuplicateNotification =
                        reportedErrors.TryGetValue(node.Id, out string? reportedMessage) &&
                        string.Equals(reportedMessage, exception.Message, StringComparison.Ordinal);

                    // A missing per-device Provider API key requires operator action.
                    // Report every occurrence even when the node has already emitted
                    // the same error, and do not depend on the node notification flag.
                    bool isMissingProviderApiKey =
                        !node.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase) &&
                        IsMissingProviderApiKeyFailure(exception);
                    bool isChangeDeviceTimeout =
                        exception is TimeoutException &&
                        string.Equals(node.Type, "change_phone", StringComparison.OrdinalIgnoreCase);
                    bool shouldNotifyTelegram =
                        WorkflowTelegramNotificationPolicy.ShouldSendNodeError(
                            config?.NotifyTelegramOnError == true,
                            exception
                        ) ||
                        isMissingProviderApiKey ||
                        isChangeDeviceTimeout;

                    if (
                        shouldNotifyTelegram &&
                        (!isDuplicateNotification || isMissingProviderApiKey)
                    )
                    {
                        try
                        {
                            await _telegramNotificationService.SendNodeErrorAsync(
                                deviceId,
                                node,
                                exception,
                                variables,
                                cancellationToken
                            );
                            reportedErrors[node.Id] = exception.Message;
                        }
                        catch (Exception telegramException) when (
                            WorkflowCancellationPolicy.ShouldPropagate(
                                telegramException,
                                cancellationToken))
                        {
                            throw;
                        }
                        catch (Exception telegramException)
                        {
                            onError?.Invoke(
                                telegramException,
                                $"Send Telegram notification failed: " +
                                $"deviceId={deviceId}, nodeId={node.Id}"
                            );
                        }
                    }

                    bool joinedControlRequested = node.Type.Equals("join_flow", StringComparison.OrdinalIgnoreCase) &&
                        (variables.ContainsKey(StopAllLoopsOnErrorKey) ||
                         variables.ContainsKey("restartWorkflowCycleRequested") ||
                         variables.ContainsKey("stopWorkflowImmediately"));
                    bool runDefaultOnError = !joinedControlRequested &&
                        config?.RunDefaultWorkflowOnError == true &&
                        variables.TryGetValue("canFallbackToDefaultWorkflow", out object? canFallback) &&
                        canFallback is true &&
                        string.Equals(node.Type, "get_variable", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(
                            WorkflowNodeConfigParser.Parse<GetVariableConfigWrapper>(node)?.GetVariable?.VariableType,
                            "phone",
                            StringComparison.OrdinalIgnoreCase
                        );
                    if (runDefaultOnError)
                    {
                        _namedCycleRunNow.Complete(deviceId);
                        variables["runDefaultWorkflowOnNextCycle"] = true;
                        variables["restartWorkflowCycle"] = true;
                    }
                    else if (!joinedControlRequested && config?.StopAllLoopsOnError == true)
                    {
                        variables[StopAllLoopsOnErrorKey] = true;
                    }
                    else if (!joinedControlRequested && (config?.RestartCycleOnError == true ||
                        (node.Type.Equals("captcha", StringComparison.OrdinalIgnoreCase) &&
                         WorkflowNodeConfigParser.Parse<CaptchaConfigWrapper>(node)?.Captcha?.FailOnEmpty == true)))
                    {
                        variables["restartWorkflowCycle"] = true;
                    }
                    else if (!joinedControlRequested && config?.RetryUntilSuccess == true &&
                        !node.Type.Equals("repeat_recaptcha", StringComparison.OrdinalIgnoreCase))
                    {
                        await StatusNotifier.NotifyAsync(
                            onStatusChanged,
                            $"{actionText} - thử lại sau 10 giây",
                            exception.Message
                        );
                        await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);

                        // Execute the whole node again. Keep the reported error so an
                        // unchanged failure does not spam Telegram every retry. A
                        // successful run clears it above; a changed message is still
                        // reported because duplicate detection compares the message.
                        continue;
                    }

                    errors.Add(new
                    {
                        nodeId = node.Id,
                        nodeType = node.Type,
                        actionText,
                        message = exception.Message
                    });

                    variables["lastWorkflowNodeError"] = exception.Message;
                    variables["lastFailedNodeAction"] = actionText;
                    variables["lastFailedNodeType"] = node.Type;
                    variables["lastFailedNodeId"] = node.Id;

                    return false;
                }
            }
        }

        private async Task WaitForDeviceReadyAsync(
            string deviceId,
            WorkflowNodeRequest node,
            string actionText,
            bool adbInterrupted,
            Action<Exception, string>? onError,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            string waitingStatus = adbInterrupted
                ? $"{actionText} - ADB bị reset hoặc mất tạm thời, đang giữ node và chờ kết nối lại"
                : $"{actionText} - thiết bị offline, đang chờ kết nối lại";
            await StatusNotifier.NotifyAsync(onStatusChanged, waitingStatus);
            await TrySendConnectionNotificationAsync(
                deviceId,
                node,
                online: false,
                adbInterrupted,
                onError,
                cancellationToken
            );

            while (!IsDeviceReady(deviceId))
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Recovery is still reachable through ADB. Let the node executor
                // reboot it to Android instead of waiting forever for Android boot
                // properties that do not exist while TWRP/recovery is running.
                if (ShouldExecutorHandleRecovery(deviceId, node))
                {
                    return;
                }

                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }

            string resumedStatus = adbInterrupted
                ? $"{actionText} - ADB đã hoạt động lại, tiếp tục chạy lại node hiện tại"
                : $"{actionText} - thiết bị đã online, tiếp tục chạy node hiện tại";
            await StatusNotifier.NotifyAsync(onStatusChanged, resumedStatus);
            await TrySendConnectionNotificationAsync(
                deviceId,
                node,
                online: true,
                adbInterrupted,
                onError,
                cancellationToken
            );
        }

        private static bool IsAdbConnectionFailure(Exception exception)
        {
            string message = exception.ToString();
            string[] connectionErrors =
            [
                "protocol fault",
                "connection reset",
                "daemon not running",
                "daemon started successfully",
                "device not found",
                "device offline",
                "no devices/emulators found",
                "cannot connect to daemon",
                "failed to start daemon",
                "server version doesn't match"
            ];

            return connectionErrors.Any(error =>
                message.Contains(error, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsMissingProviderApiKeyFailure(Exception exception)
        {
            string message = exception.ToString();

            return
                message.Contains("API key trong Provider", StringComparison.OrdinalIgnoreCase) &&
                message.Contains("chưa có", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDeviceReady(string deviceId)
        {
            try
            {
                return AdbService.IsDeviceConnected(deviceId) &&
                    (AdbService.IsBootCompleted(deviceId) || AdbService.IsBootAnimationStopped(deviceId));
            }
            catch { return false; }
        }

        private static bool ShouldExecutorHandleRecovery(
            string deviceId,
            WorkflowNodeRequest node
        )
        {
            return
                !string.Equals(node.Type, "change_phone", StringComparison.OrdinalIgnoreCase) &&
                AdbService.IsDeviceInRecovery(deviceId);
        }

        private async Task TrySendConnectionNotificationAsync(
            string deviceId,
            WorkflowNodeRequest node,
            bool online,
            bool adbInterrupted,
            Action<Exception, string>? onError,
            CancellationToken cancellationToken
        )
        {
            try
            {
                if (adbInterrupted)
                {
                    await _telegramNotificationService.SendAdbConnectionChangedAsync(
                        deviceId,
                        node,
                        online,
                        cancellationToken
                    );
                }
                else
                {
                    await _telegramNotificationService.SendDeviceConnectionChangedAsync(
                        deviceId,
                        node,
                        online,
                        cancellationToken
                    );
                }
            }
            catch (Exception exception) when (
                WorkflowCancellationPolicy.ShouldPropagate(
                    exception,
                    cancellationToken))
            {
                throw;
            }
            catch (Exception exception)
            {
                onError?.Invoke(
                    exception,
                    $"Send device connection Telegram notification failed: deviceId={deviceId}, nodeId={node.Id}"
                );
            }
        }

        private static async Task RunNodeDelayAsync(
            WorkflowNodeRequest node,
            string actionText,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            NodeBaseConfig? config =
                WorkflowNodeConfigParser.Parse<NodeBaseConfig>(
                    node
                );

            double delaySeconds =
                config?.DelaySeconds ?? 0;

            if (delaySeconds <= 0)
            {
                return;
            }

            double milliseconds =
                delaySeconds * 1000;

            if (milliseconds > int.MaxValue)
            {
                throw new Exception(
                    $"Delay của node quá lớn: " +
                    $"{delaySeconds} giây"
                );
            }

            int remainingMilliseconds =
                (int)Math.Round(milliseconds);

            while (remainingMilliseconds > 0)
            {
                double remainingSeconds =
                    remainingMilliseconds / 1000d;

                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"{actionText} - chờ " +
                    $"{remainingSeconds:0.#} giây"
                );

                int delayMilliseconds =
                    Math.Min(1000, remainingMilliseconds);

                await Task.Delay(delayMilliseconds, cancellationToken);

                remainingMilliseconds -= delayMilliseconds;
            }

            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                actionText
            );
        }

        private static WorkflowNodeRequest? GetNextNode(
            string currentNodeId,
            IReadOnlyDictionary<string, WorkflowNodeRequest> nodeById,
            IReadOnlyDictionary<string, List<WorkflowEdgeRequest>> edgesBySource,
            WorkflowNodeRequest currentNode,
            Dictionary<string, object?> variables,
            List<object> errors
        )
        {
            if (!edgesBySource.TryGetValue(
                currentNodeId,
                out List<WorkflowEdgeRequest>? outgoingEdges
            ) || outgoingEdges.Count == 0)
            {
                errors.Add(new
                {
                    nodeId = currentNodeId,
                    nodeType = currentNode.Type,
                    actionText = currentNode.ActionText.Trim(),
                    message = "Node chưa được nối tới node tiếp theo hoặc node Kết thúc"
                });

                return null;
            }

            WorkflowEdgeRequest selectedEdge = outgoingEdges[0];
            string nextNodeId = selectedEdge.Target;

            if (nodeById.TryGetValue(
                nextNodeId,
                out WorkflowNodeRequest? nextNode
            ))
            {
                return nextNode;
            }

            errors.Add(new
            {
                nodeId = currentNodeId,
                nodeType = string.Empty,
                actionText = string.Empty,
                message = $"Không tìm thấy node đích: {nextNodeId}"
            });

            return null;
        }

        private static Dictionary<string, WorkflowNodeRequest>
            BuildNodeDictionary(
                IEnumerable<WorkflowNodeRequest> nodes
            )
        {
            return nodes
                .Where(node =>
                    !string.IsNullOrWhiteSpace(node.Id)
                )
                .GroupBy(
                    node => node.Id,
                    StringComparer.OrdinalIgnoreCase
                )
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase
                );
        }

        private static Dictionary<string, List<WorkflowEdgeRequest>>
            BuildEdgesBySourceDictionary(
                IEnumerable<WorkflowEdgeRequest>? edges
            )
        {
            if (edges == null)
            {
                return new Dictionary<string, List<WorkflowEdgeRequest>>(
                    StringComparer.OrdinalIgnoreCase
                );
            }

            return edges
                .Where(edge =>
                    !string.IsNullOrWhiteSpace(edge.Source) &&
                    !string.IsNullOrWhiteSpace(edge.Target)
                )
                .GroupBy(
                    edge => edge.Source,
                    StringComparer.OrdinalIgnoreCase
                )
                .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        }

        private static string AppendWorkflowContext(
            string message,
            IReadOnlyDictionary<string, object?> variables
        )
        {
            if (message.Contains("\n└─ Code:", StringComparison.Ordinal))
            {
                return message;
            }

            static string GetValue(
                IReadOnlyDictionary<string, object?> source,
                params string[] keys
            )
            {
                foreach (string key in keys)
                {
                    KeyValuePair<string, object?> match = source.FirstOrDefault(item =>
                        string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase)
                    );
                    string value = match.Value?.ToString()?.Trim() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }

                return "--";
            }

            string account = GetValue(variables, "account", "gmail");
            string otp = GetValue(variables, "otp");
            string password = GetValue(variables, "password");
            string code = GetValue(variables, "code");

            return
                $"{message}{Environment.NewLine}" +
                $"└─ Code: {code} | Account: {account} | OTP: {otp} | Password: {password}";
        }
    }
}
