namespace H2.Server.Android.Services.Workflow;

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
