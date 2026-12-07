using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Helpers
{
    public static class StatusNotifier
    {
        public static Task NotifyAsync<TStatus>(
            Func<TStatus, string?, Task>? callback,
            TStatus status,
            string? message = null
        )
        {
            return callback?.Invoke(status, message)
                ?? Task.CompletedTask;
        }
    }
}
