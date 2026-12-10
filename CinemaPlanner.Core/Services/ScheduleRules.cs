using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;

namespace CinemaPlanner.Core.Services;

/// <summary>Правила розміщення сеансу в розкладі.</summary>
public class ScheduleRules
{
    public static readonly TimeSpan Cleaning = TimeSpan.FromMinutes(15);

    private readonly IRepository<FilmEntity> _films;
    private readonly IRepository<Session> _sessions;

    public ScheduleRules(IRepository<FilmEntity> films, IRepository<Session> sessions)
    {
        _films = films;
        _sessions = sessions;
    }

    /// <summary>Повертає причину відмови або null, якщо сеанс можна розмістити.</summary>
    public string? CheckPlacement(FilmEntity film, Session candidate)
    {
        if (!film.CanScheduleAt(candidate.Start))
            return $"Недопустимий час: {film.ScheduleRule}.";

        DateTime end = candidate.Start + film.GetDuration();
        if (end > candidate.Start.Date.AddDays(1))
            return "Сеанс має закінчитися до півночі.";

        foreach (Session other in _sessions.GetAll()
                     .Where(s => s.Id != candidate.Id && s.HallId == candidate.HallId))
        {
            if (_films.GetById(other.FilmId) is not { } otherFilm)
                continue;

            DateTime otherEnd = other.Start + otherFilm.GetDuration();
            if (candidate.Start < otherEnd + Cleaning && other.Start < end + Cleaning)
                return $"Зала зайнята: «{otherFilm.Title}» {other.Start:HH:mm}–{otherEnd:HH:mm} " +
                       "(між сеансами потрібно 15 хв на прибирання).";
        }

        return null;
    }
}
