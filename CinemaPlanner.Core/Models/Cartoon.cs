namespace CinemaPlanner.Core.Models;

/// <summary>Мультфільм: стрічки понад 80 хв мають перерву 10 хв.</summary>
public class Cartoon : FilmEntity
{
    public string Studio { get; set; } = string.Empty;

    public override FilmKind Kind => FilmKind.Cartoon;
    public override string KindName => "Мультфільм";
    public override string Details => $"Студія: {Studio}";
    public override string ScheduleRule => "мультфільми показують з 09:00 до 20:00";

    public override TimeSpan GetDuration() =>
        TimeSpan.FromMinutes(RunningMinutes + (RunningMinutes > 80 ? 10 : 0));

    public override bool CanScheduleAt(DateTime start) => start.Hour >= 9 && start.Hour < 20;
}
