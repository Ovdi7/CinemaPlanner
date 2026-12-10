using CinemaPlanner.Core.Services;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.App.ViewModels;

/// <summary>Спільний рядок стану для всіх вкладок.</summary>
public class StatusViewModel : ViewModelBase
{
    private readonly ILogger<StatusViewModel> _logger;
    private string _message = "Готово до роботи.";
    private bool _isError;

    public StatusViewModel(ILogger<StatusViewModel> logger) => _logger = logger;

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsError
    {
        get => _isError;
        private set => SetProperty(ref _isError, value);
    }

    public bool Show(OperationResult result)
    {
        Message = result.Message;
        IsError = !result.Success;
        return result.Success;
    }

    /// <summary>Помилка введення, що не дійшла до сервісу.</summary>
    public void InputError(string message)
    {
        _logger.LogWarning("Помилка введення: {Message}", message);
        Show(OperationResult.Fail(message));
    }
}
