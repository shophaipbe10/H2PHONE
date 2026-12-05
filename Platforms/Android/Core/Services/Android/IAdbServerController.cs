namespace H2.Android.Core.Services.Android;

public interface IAdbServerController
{
    Task RestartAsync(CancellationToken cancellationToken);
}

