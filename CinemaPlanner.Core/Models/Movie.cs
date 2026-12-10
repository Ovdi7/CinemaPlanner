namespace CinemaPlanner.Core.Models;

/// <summary>Художній фільм: перед показом ідуть трейлери (10 хв).</summary>
public class Movie : FilmEntity
{
    public string Director { get; set; } = string.Empty;
    public int AgeLimit { get; set; }

    public override FilmKind Kind => FilmKind.Movie;
    public override string KindName => "Фільм";
    public override string Details => $"Режисер: {Director}, {AgeLimit}+";
    public override string ScheduleRule =>
        AgeLimit >= 18 ? "фільми 18+ показують з 18:00" : "фільми показують з 09:00";

    public override TimeSpan GetDuration() => TimeSpan.FromMinutes(RunningMinutes + 10);

    public override bool CanScheduleAt(DateTime start) => start.Hour >= (AgeLimit >= 18 ? 18 : 9);
}
