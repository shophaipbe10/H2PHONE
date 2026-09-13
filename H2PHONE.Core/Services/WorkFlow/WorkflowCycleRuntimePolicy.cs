namespace H2PHONE.Core.Services.WorkFlow
{
    internal static class WorkflowCycleRuntimePolicy
    {
        public static bool UseNamedRule(bool regPhoneEnabled) => regPhoneEnabled;
    }
}
