using System.Text.Json.Serialization;

namespace CinemaPlanner.Core.Models;

public enum FilmKind
{
    Movie,
    Documentary,
    Cartoon,
}

/// <summary>Базовий клас кінопродукції (предметна область з ЛР 2).</summary>
[JsonDerivedType(typeof(Movie), "movie")]
[JsonDerivedType(typeof(Documentary), "documentary")]
[JsonDerivedType(typeof(Cartoon), "cartoon")]
public abstract class FilmEntity : IEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int RunningMinutes { get; set; }

    [JsonIgnore] public abstract FilmKind Kind { get; }
    [JsonIgnore] public abstract string KindName { get; }
    [JsonIgnore] public abstract string Details { get; }

    /// <summary>Пояснення обмеження на час показу.</summary>
    [JsonIgnore] public abstract string ScheduleRule { get; }

    [JsonIgnore] public string DurationText => GetDuration().ToString(@"h\:mm");

    /// <summary>Скільки часу сеанс займає залу.</summary>
    public abstract TimeSpan GetDuration();

    /// <summary>Чи можна починати показ у вказаний час.</summary>
    public abstract bool CanScheduleAt(DateTime start);
}
