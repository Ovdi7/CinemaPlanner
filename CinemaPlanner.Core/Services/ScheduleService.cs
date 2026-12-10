using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Core.Services;

/// <summary>Рядок розкладу для відображення.</summary>
public record SessionInfo(
    int Id, int FilmId, int HallId, DateTime Start, DateTime End,
    string Film, string Hall, decimal Price, int Sold, int Capacity)
{
    public int Free => Capacity - Sold;
    public decimal Revenue => Price * Sold;
}

/// <summary>Сеанси та продаж квитків.</summary>
public class ScheduleService : ServiceBase
{
    public const decimal MaxPrice = 1000;

    private readonly IRepository<FilmEntity> _films;
    private readonly IRepository<Hall> _halls;
    private readonly IRepository<Session> _sessions;
    private readonly ScheduleRules _rules;
    private readonly TimeProvider _clock;

    public ScheduleService(
        IRepository<FilmEntity> films, IRepository<Hall> halls, IRepository<Session> sessions,
        ScheduleRules rules, TimeProvider clock, ILogger<ScheduleService> logger) : base(logger)
    {
        _films = films;
        _halls = halls;
        _sessions = sessions;
        _rules = rules;
        _clock = clock;
    }

    private DateTime Now => _clock.GetLocalNow().DateTime;

    /// <summary>Розклад із фільтрами за датою та назвою фільму (складений LINQ-запит).</summary>
    public IReadOnlyList<SessionInfo> GetSchedule(DateOnly? day = null, string? text = null) =>
        (from session in _sessions.GetAll()
         join film in _films.GetAll() on session.FilmId equals film.Id
         join hall in _halls.GetAll() on session.HallId equals hall.Id
         where day is null || DateOnly.FromDateTime(session.Start) == day
         where string.IsNullOrWhiteSpace(text) ||
               film.Title.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase)
         orderby session.Start, hall.Name
         select new SessionInfo(
             session.Id, film.Id, hall.Id, session.Start, session.Start + film.GetDuration(),
             film.Title, hall.Name, session.Price, session.SoldTickets, hall.Capacity))
        .ToList();

    public OperationResult Add(int filmId, int hallId, DateTime start, decimal price)
    {
        var session = new Session { FilmId = filmId, HallId = hallId, Start = start, Price = price };
        if (Validate(session) is { } error)
            return Reject(error);

        _sessions.Add(session);
        return Done($"Заплановано сеанс {start:dd.MM.yyyy HH:mm}");
    }

    public OperationResult Update(int id, int filmId, int hallId, DateTime start, decimal price)
    {
        if (_sessions.GetById(id) is not { } current)
            return Reject("Сеанс не знайдено.");
        if (current.SoldTickets > 0 && current.FilmId != filmId)
            return Reject("Не можна змінити фільм: квитки вже продано.");

        var session = new Session
        {
            Id = id, FilmId = filmId, HallId = hallId, Start = start,
            Price = price, SoldTickets = current.SoldTickets,
        };
        if (Validate(session) is { } error)
            return Reject(error);

        _sessions.Update(session);
        return Done($"Оновлено сеанс {start:dd.MM.yyyy HH:mm}");
    }

    public OperationResult Remove(int id)
    {
        if (_sessions.GetById(id) is not { } session)
            return Reject("Сеанс не знайдено.");
        if (session.SoldTickets > 0)
            return Reject("Не можна видалити сеанс із проданими квитками.");

        _sessions.Remove(id);
        return Done($"Видалено сеанс {session.Start:dd.MM.yyyy HH:mm}");
    }

    public OperationResult SellTickets(int sessionId, int count)
    {
        if (_sessions.GetById(sessionId) is not { } session)
            return Reject("Сеанс не знайдено.");
        if (_halls.GetById(session.HallId) is not { } hall)
            return Reject("Залу не знайдено.");
        if (count <= 0)
            return Reject("Кількість квитків має бути додатною.");
        if (session.Start <= Now)
            return Reject("Сеанс уже почався.");

        int free = hall.Capacity - session.SoldTickets;
        if (count > free)
            return Reject($"Недостатньо місць: вільно {free}.");

        session.SoldTickets += count;
        _sessions.Update(session);
        return Done($"Продано квитків: {count} на суму {count * session.Price:0.##} грн");
    }

    private string? Validate(Session session)
    {
        if (_films.GetById(session.FilmId) is not { } film)
            return "Виберіть фільм.";
        if (_halls.GetById(session.HallId) is not { } hall)
            return "Виберіть залу.";
        if (session.Price <= 0 || session.Price > MaxPrice)
            return $"Ціна має бути більшою за 0 і не більшою за {MaxPrice} грн.";
        if (session.Start <= Now)
            return "Сеанс не можна запланувати в минулому.";
        if (session.SoldTickets > hall.Capacity)
            return "У вибраній залі не вистачає місць для проданих квитків.";
        return _rules.CheckPlacement(film, session);
    }
}
