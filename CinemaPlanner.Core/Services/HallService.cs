using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Core.Services;

/// <summary>Правила роботи із залами.</summary>
public class HallService : ServiceBase
{
    public const int MaxCapacity = 500;

    private readonly IRepository<Hall> _halls;
    private readonly IRepository<Session> _sessions;

    public HallService(IRepository<Hall> halls, IRepository<Session> sessions, ILogger<HallService> logger)
        : base(logger)
    {
        _halls = halls;
        _sessions = sessions;
    }

    public IReadOnlyList<Hall> GetAll() => _halls.GetAll().OrderBy(h => h.Name).ToList();

    public OperationResult Add(string name, int capacity)
    {
        if (Validate(name, capacity, ignoreId: 0) is { } error)
            return Reject(error);

        _halls.Add(new Hall { Name = name.Trim(), Capacity = capacity });
        return Done($"Додано залу «{name.Trim()}»");
    }

    public OperationResult Update(int id, string name, int capacity)
    {
        if (_halls.GetById(id) is null)
            return Reject("Залу не знайдено.");
        if (Validate(name, capacity, id) is { } error)
            return Reject(error);
        if (_sessions.GetAll().Any(s => s.HallId == id && s.SoldTickets > capacity))
            return Reject("На один із сеансів уже продано більше квитків, ніж нова місткість.");

        _halls.Update(new Hall { Id = id, Name = name.Trim(), Capacity = capacity });
        return Done($"Оновлено залу «{name.Trim()}»");
    }

    public OperationResult Remove(int id)
    {
        if (_halls.GetById(id) is not { } hall)
            return Reject("Залу не знайдено.");
        if (_sessions.GetAll().Any(s => s.HallId == id))
            return Reject($"У залі «{hall.Name}» є сеанси, спочатку видаліть їх.");

        _halls.Remove(id);
        return Done($"Видалено залу «{hall.Name}»");
    }

    private string? Validate(string name, int capacity, int ignoreId)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Введіть назву зали.";
        if (capacity < 1 || capacity > MaxCapacity)
            return $"Місткість має бути від 1 до {MaxCapacity}.";
        if (_halls.GetAll().Any(h => h.Id != ignoreId &&
                string.Equals(h.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            return "Зала з такою назвою вже є.";
        return null;
    }
}
