using H2PHONE.Core.Helpers;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.Devices;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.WorkFlow.Helpers;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowService
    {
        private readonly WorkflowSqliteService _workflowSqliteService;
        private readonly WorkflowNodeExecutor _workflowNodeExecutor;

        public WorkflowService(
            WorkflowSqliteService workflowSqliteService,
            WorkflowNodeExecutor workflowNodeExecutor
        )
        {
            _workflowSqliteService = workflowSqliteService;
            _workflowNodeExecutor = workflowNodeExecutor;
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

            Dictionary<string, string> nextNodeIdBySource =
                BuildNextNodeDictionary(request.Edges);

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
                            nextNodeIdBySource,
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
                            nextNodeIdBySource,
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

            return new
            {
                success = !hasError,
                hasError,
                message = hasError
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
            IReadOnlyDictionary<string, string> nextNodeIdBySource,
            Func<string, RandomDeviceRequest, Task<DeviceModel?>> randomDeviceInfoAsync,
            Func<string, DeviceModel, bool, Task> changeDeviceInfoAsync,
            Action<Exception, string>? onError,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged = null
        )
        {
            Dictionary<string, object?> variables = new();
            List<object> errors = new();

            try
            {
                WorkflowNodeRequest? currentNode = startNode;

                HashSet<string> visitedNodeIds =
                    new(StringComparer.OrdinalIgnoreCase);

                while (currentNode != null)
                {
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
                        nextNodeIdBySource,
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
                    onStatusChanged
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
            Func<string, string?, Task>? onStatusChanged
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

                await Task.Delay(delayMilliseconds);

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
            IReadOnlyDictionary<string, string> nextNodeIdBySource,
            List<object> errors
        )
        {
            if (!nextNodeIdBySource.TryGetValue(
                currentNodeId,
                out string? nextNodeId
            ))
            {
                return null;
            }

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

        private static Dictionary<string, string>
            BuildNextNodeDictionary(
                IEnumerable<WorkflowEdgeRequest>? edges
            )
        {
            if (edges == null)
            {
                return new Dictionary<string, string>(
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
                .ToDictionary(
                    group => group.Key,
                    group => group.First().Target,
                    StringComparer.OrdinalIgnoreCase
                );
        }
    }
}
