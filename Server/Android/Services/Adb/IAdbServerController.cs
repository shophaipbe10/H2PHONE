namespace H2.Server.Android.Services.Adb;

public interface IAdbServerController
{
    Task RestartAsync(CancellationToken cancellationToken);
}

