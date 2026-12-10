using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Core.Services;

/// <summary>Дані форми фільму.</summary>
public record FilmData(FilmKind Kind, string Title, int RunningMinutes, string Extra, int AgeLimit = 0);

/// <summary>Правила роботи з репертуаром.</summary>
public class FilmService : ServiceBase
{
    public const int MaxMinutes = 300;

    private readonly IRepository<FilmEntity> _films;
    private readonly IRepository<Session> _sessions;
    private readonly ScheduleRules _rules;

    public FilmService(
        IRepository<FilmEntity> films, IRepository<Session> sessions,
        ScheduleRules rules, ILogger<FilmService> logger) : base(logger)
    {
        _films = films;
        _sessions = sessions;
        _rules = rules;
    }

    /// <summary>Пошук за частиною назви та фільтр за типом.</summary>
    public IReadOnlyList<FilmEntity> Search(string? text = null, FilmKind? kind = null) =>
        _films.GetAll()
            .Where(f => string.IsNullOrWhiteSpace(text) ||
                        f.Title.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .Where(f => kind is null || f.Kind == kind)
            .OrderBy(f => f.Title, StringComparer.CurrentCulture)
            .ToList();

    public OperationResult Add(FilmData data)
    {
        if (Validate(data, ignoreId: 0) is { } error)
            return Reject(error);

        FilmEntity film = Create(data);
        _films.Add(film);
        return Done($"Додано фільм «{film.Title}»");
    }

    public OperationResult Update(int id, FilmData data)
    {
        if (_films.GetById(id) is null)
            return Reject("Фільм не знайдено.");
        if (Validate(data, id) is { } error)
            return Reject(error);

        FilmEntity film = Create(data);
        film.Id = id;

        // Зміна тривалості чи типу не повинна зламати вже складений розклад.
        foreach (Session session in _sessions.GetAll().Where(s => s.FilmId == id))
        {
            if (_rules.CheckPlacement(film, session) is { } conflict)
                return Reject($"Зміни порушують сеанс {session.Start:dd.MM HH:mm}. {conflict}");
        }

        _films.Update(film);
        return Done($"Оновлено фільм «{film.Title}»");
    }

    public OperationResult Remove(int id)
    {
        if (_films.GetById(id) is not { } film)
            return Reject("Фільм не знайдено.");
        if (_sessions.GetAll().Any(s => s.FilmId == id))
            return Reject($"Фільм «{film.Title}» є в розкладі, спочатку видаліть сеанси.");

        _films.Remove(id);
        return Done($"Видалено фільм «{film.Title}»");
    }

    private string? Validate(FilmData data, int ignoreId)
    {
        if (string.IsNullOrWhiteSpace(data.Title))
            return "Введіть назву фільму.";
        if (data.RunningMinutes < 1 || data.RunningMinutes > MaxMinutes)
            return $"Тривалість має бути від 1 до {MaxMinutes} хвилин.";
        if (string.IsNullOrWhiteSpace(data.Extra))
            return "Заповніть режисера, тему або студію.";
        if (data.AgeLimit < 0 || data.AgeLimit > 18)
            return "Вікове обмеження має бути від 0 до 18.";
        if (_films.GetAll().Any(f => f.Id != ignoreId &&
                string.Equals(f.Title, data.Title.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            return "Фільм з такою назвою вже є.";
        return null;
    }

    private static FilmEntity Create(FilmData data)
    {
        FilmEntity film = data.Kind switch
        {
            FilmKind.Movie => new Movie { Director = data.Extra.Trim(), AgeLimit = data.AgeLimit },
            FilmKind.Documentary => new Documentary { Topic = data.Extra.Trim() },
            FilmKind.Cartoon => new Cartoon { Studio = data.Extra.Trim() },
            _ => throw new ArgumentOutOfRangeException(nameof(data)),
        };
        film.Title = data.Title.Trim();
        film.RunningMinutes = data.RunningMinutes;
        return film;
    }
}
