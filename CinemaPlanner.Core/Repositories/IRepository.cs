using CinemaPlanner.Core.Models;

namespace CinemaPlanner.Core.Repositories;

public interface IRepository<T> where T : class, IEntity
{
    IReadOnlyList<T> GetAll();
    T? GetById(int id);

    /// <summary>Додає об'єкт і призначає йому наступний вільний Id.</summary>
    void Add(T item);

    bool Update(T item);
    bool Remove(int id);
}
