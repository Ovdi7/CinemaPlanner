namespace CinemaPlanner.Core.Models;

/// <summary>Документальний фільм з обговоренням після показу (20 хв).</summary>
public class Documentary : FilmEntity
{
    public string Topic { get; set; } = string.Empty;

    public override FilmKind Kind => FilmKind.Documentary;
    public override string KindName => "Документальний";
    public override string Details => $"Тема: {Topic}";
    public override string ScheduleRule => "документальні покази — лише в будні з 09:00";

    public override TimeSpan GetDuration() => TimeSpan.FromMinutes(RunningMinutes + 20);

    public override bool CanScheduleAt(DateTime start) =>
        start.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && start.Hour >= 9;
}
