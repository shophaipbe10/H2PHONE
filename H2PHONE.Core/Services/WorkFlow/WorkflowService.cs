using H2PHONE.Core.Helpers;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.Config;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.Devices;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.WorkFlow.Helpers;
using H2PHONE.Core.Services.Config;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowService
    {
        private readonly WorkflowSqliteService _workflowSqliteService;
        private readonly WorkflowNodeExecutor _workflowNodeExecutor;
        private readonly LinkQuotaService _linkQuotaService;
        private readonly ConfigService _configService;
        private readonly WorkflowCancellationService _workflowCancellationService;

        public WorkflowService(
            WorkflowSqliteService workflowSqliteService,
            WorkflowNodeExecutor workflowNodeExecutor,
            LinkQuotaService linkQuotaService,
            ConfigService configService,
            WorkflowCancellationService workflowCancellationService
        )
        {
            _workflowSqliteService = workflowSqliteService;
            _workflowNodeExecutor = workflowNodeExecutor;
            _linkQuotaService = linkQuotaService;
            _configService = configService;
            _workflowCancellationService = workflowCancellationService;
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
            Func<string, string, string?, Task>? onStatusChanged = null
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

            if (string.Equals(
                request.RunMode,
                "parallel",
                StringComparison.OrdinalIgnoreCase
            ))
            {
                IEnumerable<Task<object>> tasks =
                    request.DeviceIds.Select(deviceId =>
                    {
                        Func<string, string?, Task>? deviceStatusChanged =
                            onStatusChanged == null
                                ? null
                                : (descriptionStatus, errorMessage) =>
                                    onStatusChanged(
                                        deviceId,
                                        descriptionStatus,
                                        errorMessage
                                    );

                        return RunDeviceWorkflowAsync(
                            deviceId,
                            startNode,
                            nodeById,
                            edgesBySource,
                            randomDeviceInfoAsync,
                            changeDeviceInfoAsync,
                            onError,
                            onWarning,
                            deviceStatusChanged
                        );
                    });

                object[] parallelResults =
                    await Task.WhenAll(tasks);

                results.AddRange(parallelResults);
            }
            else
            {
                foreach (string deviceId in request.DeviceIds)
                {
                    Func<string, string?, Task>? deviceStatusChanged =
                        onStatusChanged == null
                            ? null
                            : (descriptionStatus, errorMessage) =>
                                onStatusChanged(
                                    deviceId,
                                    descriptionStatus,
                                    errorMessage
                                );

                    object result =
                        await RunDeviceWorkflowAsync(
                            deviceId,
                            startNode,
                            nodeById,
                            edgesBySource,
                            randomDeviceInfoAsync,
                            changeDeviceInfoAsync,
                            onError,
                            onWarning,
                            deviceStatusChanged
                        );

                    results.Add(result);
                }
            }

            bool hasError = results.Any(result =>
            {
                object? value = result
                    .GetType()
                    .GetProperty("hasError")
                    ?.GetValue(result);

                return value is true;
            });
            bool stopped = results.Any(result =>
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
                    ? "Đã chạy workflow nhưng có lỗi"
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
            List<object> errors = new();
            CancellationToken cancellationToken = _workflowCancellationService.GetToken(deviceId);

            try
            {
                WorkflowNodeRequest? currentNode = startNode;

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
                            onError, onWarning, onStatusChanged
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
                        onStatusChanged
                    );

                    if (nodeSucceeded && onNodeSucceeded != null)
                        await onNodeSucceeded(currentNode);

                    if (variables.TryGetValue("workflowQuotaCompleted", out object? completed) && completed is true)
                    {
                        break;
                    }

                    if (
                        !nodeSucceeded &&
                        string.Equals(
                            currentNode.Type,
                            "install_app",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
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

                return new
                {
                    deviceId,
                    success = !hasError,
                    hasError,
                    errorCount = errors.Count,
                    message = hasError
                        ? "Run workflow completed with errors"
                        : "Run workflow success",
                    variables,
                    errors
                };
            }
            catch (OperationCanceledException)
            {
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
                onError?.Invoke(
                    exception,
                    $"Run workflow failed: {deviceId}"
                );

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
                    errorCount = errors.Count,
                    message = exception.Message,
                    variables,
                    errors
                };
            }
            finally
            {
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
            Func<string, string?, Task>? onStatusChanged
        )
        {
            WorkflowCycleConfig? config = WorkflowNodeConfigParser
                .Parse<WorkflowCycleConfigWrapper>(node)?.WorkflowCycle;
            if (config == null)
                throw new Exception("Node vòng lặp chưa có cấu hình");

            List<WorkflowCycleLink> configuredLinks = config.Links;
            if (!string.IsNullOrWhiteSpace(config.LinkConfigId) || !string.IsNullOrWhiteSpace(config.ScheduleConfigId))
            {
                ProviderConfig savedConfig = await _configService.GetConfigAsync();
                LinkSetConfig? linkSet = savedConfig.LinkConfigs.FirstOrDefault(item =>
                    string.Equals(item.Id, config.LinkConfigId, StringComparison.OrdinalIgnoreCase));
                ScheduleConfig? schedule = savedConfig.ScheduleConfigs.FirstOrDefault(item =>
                    string.Equals(item.Id, config.ScheduleConfigId, StringComparison.OrdinalIgnoreCase));
                if (linkSet == null) throw new Exception("Không tìm thấy bộ code đã chọn trong Cấu hình code");
                if (schedule == null) throw new Exception("Không tìm thấy mẫu lượt đã chọn trong Cấu hình lượt");

                List<WorkflowCycleRule> rules = ResolveScheduleRules(config.Rules, schedule);
                List<WorkflowCycleRule> afterRules = ResolveScheduleRules(config.AfterRules, schedule);
                configuredLinks = linkSet.Links.Select(item => new WorkflowCycleLink
                {
                    Url = item.Value,
                    Target = item.Quota,
                    CycleLength = schedule.CycleLength,
                    DefaultWorkflowId = config.DefaultWorkflowId,
                    Rules = rules,
                    AfterRules = afterRules
                }).ToList();
            }

            if (configuredLinks.Count == 0)
                throw new Exception("Node vòng lặp chưa cấu hình code");

            int consecutiveErrors = 0;
            int maxErrors = Math.Max(1, config.MaxConsecutiveErrors);
            CancellationToken cancellationToken = _workflowCancellationService.GetToken(deviceId);
            while (consecutiveErrors < maxErrors)
            {
                cancellationToken.ThrowIfCancellationRequested();
                LinkQuotaService.Reservation? reservation = await _linkQuotaService
                    .ReserveAsync(configuredLinks, config.Mode ?? "random");
                if (reservation == null) return;

                WorkflowCycleLink? linkConfig = configuredLinks.FirstOrDefault(item =>
                    string.Equals(item.Url?.Trim(), reservation.Url, StringComparison.OrdinalIgnoreCase));
                if (linkConfig == null)
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    throw new Exception($"Không tìm thấy cấu hình cho code: {reservation.Url}");
                }

                int cycleLength = Math.Max(1, linkConfig.CycleLength);
                int position = ((reservation.Sequence - 1) % cycleLength) + 1;
                string workflowId = ResolveScheduledWorkflow(linkConfig, position, false);
                if (string.IsNullOrWhiteSpace(workflowId))
                {
                    await _linkQuotaService.ReleaseAsync(reservation.Token);
                    throw new Exception($"Code {reservation.Url} chưa chọn workflow mặc định");
                }

                Dictionary<string, object?> childVariables = new()
                {
                    ["linkCode"] = reservation.Url,
                    ["linkQuotaToken"] = reservation.Token,
                    ["linkRunNumber"] = reservation.Sequence,
                    ["cyclePosition"] = position
                };

                HashSet<string> triggeredAfterWorkflows = new(StringComparer.OrdinalIgnoreCase);
                bool successNodeReached = false;
                bool saved = await RunSavedWorkflowAsync(
                    workflowId, deviceId, childVariables, randomDeviceInfoAsync,
                    changeDeviceInfoAsync, onError, onWarning, onStatusChanged,
                    onNodeSucceeded: async completedNode =>
                    {
                        if (string.Equals(config.SuccessNodeType, completedNode.Type, StringComparison.OrdinalIgnoreCase))
                            successNodeReached = true;
                        IEnumerable<WorkflowCycleRule> matchingRules = linkConfig.AfterRules.Where(rule =>
                            ParsePositions(rule.Positions).Contains(position) &&
                            string.Equals(rule.TriggerNodeType, completedNode.Type, StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrWhiteSpace(rule.WorkflowId));
                        foreach (WorkflowCycleRule rule in matchingRules)
                        {
                            string afterId = rule.WorkflowId!.Trim();
                            string triggerKey = $"{afterId}:{rule.TriggerNodeType}";
                            if (!triggeredAfterWorkflows.Add(triggerKey)) continue;
                            await RunSavedWorkflowAsync(
                                afterId, deviceId, new Dictionary<string, object?>(),
                                randomDeviceInfoAsync, changeDeviceInfoAsync, onError, onWarning,
                                onStatusChanged, requireSavedData: false
                            );
                        }
                    }
                );
                if (!saved || !successNodeReached)
                {
                    consecutiveErrors++;
                    continue;
                }

                consecutiveErrors = 0;
            }

            throw new Exception($"Dừng vòng lặp sau {maxErrors} lượt lỗi liên tiếp trên device {deviceId}");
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
            bool requireSavedData = true,
            Func<WorkflowNodeRequest, Task>? onNodeSucceeded = null
        )
        {
            WorkflowFileItem? workflow = await _workflowSqliteService.GetByIdAsync(workflowId);
            if (workflow == null) throw new Exception($"Không tìm thấy workflow con: {workflowId}");
            if (workflow.Nodes.Any(item =>
                item.Type.Equals("workflow_cycle", StringComparison.OrdinalIgnoreCase) ||
                item.Type.Equals("random_link", StringComparison.OrdinalIgnoreCase)))
                throw new Exception("Workflow con không được chứa node vòng lặp hoặc Random code");
            WorkflowNodeRequest? start = workflow.Nodes.FirstOrDefault(item =>
                item.Type.Equals("start", StringComparison.OrdinalIgnoreCase));
            if (start == null) throw new Exception($"Workflow con {workflow.Name} không có node Start");

            await RunDeviceWorkflowAsync(
                deviceId, start, BuildNodeDictionary(workflow.Nodes),
                BuildEdgesBySourceDictionary(workflow.Edges), randomDeviceInfoAsync,
                changeDeviceInfoAsync, onError, onWarning, onStatusChanged, variables, onNodeSucceeded
            );
            return !requireSavedData || variables.ContainsKey("savedData");
        }

        private static string ResolveScheduledWorkflow(WorkflowCycleLink link, int position, bool after)
        {
            IEnumerable<WorkflowCycleRule> rules = after ? link.AfterRules : link.Rules;
            WorkflowCycleRule? matched = rules.FirstOrDefault(rule => ParsePositions(rule.Positions).Contains(position));
            return matched?.WorkflowId?.Trim()
                ?? (after ? string.Empty : link.DefaultWorkflowId?.Trim() ?? string.Empty);
        }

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
                    ScheduleGroupId = rule.ScheduleGroupId,
                    Positions = group?.Positions ?? rule.Positions,
                    WorkflowId = rule.WorkflowId,
                    TriggerNodeType = rule.TriggerNodeType
                };
            }).ToList();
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

        private async Task<bool> RunNodeSafeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            List<object> errors,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged = null
        )
        {
            string actionText =
                node.ActionText.Trim();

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
                    _workflowCancellationService.GetToken(deviceId)
                );

                await _workflowNodeExecutor.ExecuteAsync(
                    deviceId,
                    node,
                    variables,
                    randomDeviceInfoAsync,
                    changeDeviceInfoAsync,
                    onWarning
                );

                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"{actionText} thành công"
                );

                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                onError?.Invoke(
                    exception,
                    $"Run node failed but continue: " +
                    $"deviceId={deviceId}, " +
                    $"nodeId={node.Id}, " +
                    $"type={node.Type}"
                );

                errors.Add(new
                {
                    nodeId = node.Id,
                    nodeType = node.Type,
                    actionText,
                    message = exception.Message
                });

                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"{actionText} thất bại",
                    exception.Message
                );

                return false;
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
    }
}
