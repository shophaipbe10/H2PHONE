namespace H2PHONE.Core.Services.Android;

public interface IAdbServerController
{
    Task RestartAsync(CancellationToken cancellationToken);
}

