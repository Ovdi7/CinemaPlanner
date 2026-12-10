using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Core.Services;

/// <summary>Спільне логування результатів дій.</summary>
public abstract class ServiceBase
{
    private readonly ILogger _logger;

    protected ServiceBase(ILogger logger) => _logger = logger;

    protected OperationResult Done(string message)
    {
        _logger.LogInformation("{Message}", message);
        return OperationResult.Ok(message);
    }

    protected OperationResult Reject(string message)
    {
        _logger.LogWarning("Відмова: {Message}", message);
        return OperationResult.Fail(message);
    }
}
