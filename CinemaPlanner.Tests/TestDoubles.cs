using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using CinemaPlanner.Core.Services;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Tests;

/// <summary>Годинник із фіксованим часом: тести не залежать від поточної дати.</summary>
public class FixedClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Логер, що запам'ятовує повідомлення.</summary>
public class ListLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        Entries.Add((logLevel, formatter(state, exception)));
}

/// <summary>Сервіси з репозиторіями в пам'яті, одним фільмом і однією залою.</summary>
public class TestCinema
{
    public InMemoryRepository<FilmEntity> Films { get; } = new();
    public InMemoryRepository<Hall> Halls { get; } = new();
    public InMemoryRepository<Session> Sessions { get; } = new();
    public ListLogger<ScheduleService> Log { get; } = new();

    public FilmService FilmService { get; }
    public HallService HallService { get; }
    public ScheduleService Schedule { get; }

    public TestCinema()
    {
        var rules = new ScheduleRules(Films, Sessions);
        FilmService = new FilmService(Films, Sessions, rules, new ListLogger<FilmService>());
        HallService = new HallService(Halls, Sessions, new ListLogger<HallService>());
        Schedule = new ScheduleService(Films, Halls, Sessions, rules, new FixedClock(), Log);

        Films.Add(new Movie { Title = "Дюна", RunningMinutes = 110, Director = "Вільнев" }); // Id 1, сеанс 2 год
        Halls.Add(new Hall { Name = "Червона", Capacity = 50 });                             // Id 1
    }

    /// <summary>Понеділок, 7 грудня 2026.</summary>
    public static DateTime At(int hour, int minute = 0) => new(2026, 12, 7, hour, minute, 0);
}
