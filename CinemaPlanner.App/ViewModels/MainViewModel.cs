namespace CinemaPlanner.App.ViewModels;

/// <summary>Головна модель подання об'єднує вкладки.</summary>
public class MainViewModel
{
    public MainViewModel(
        FilmsViewModel films, SessionsViewModel sessions, HallsViewModel halls, StatusViewModel status)
    {
        Films = films;
        Sessions = sessions;
        Halls = halls;
        Status = status;
        films.Changed += sessions.Refresh;
        halls.Changed += sessions.Refresh;
    }

    public FilmsViewModel Films { get; }
    public SessionsViewModel Sessions { get; }
    public HallsViewModel Halls { get; }
    public StatusViewModel Status { get; }
}
