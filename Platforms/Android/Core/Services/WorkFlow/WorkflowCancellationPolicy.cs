namespace H2.Android.Core.Services.WorkFlow;

internal static class WorkflowCancellationPolicy
{
    internal static bool ShouldPropagate(
        Exception exception,
        CancellationToken workflowCancellationToken)
    {
        return exception is OperationCanceledException &&
            workflowCancellationToken.IsCancellationRequested;
    }
}
