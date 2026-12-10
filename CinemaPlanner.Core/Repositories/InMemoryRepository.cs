using CinemaPlanner.Core.Models;

namespace CinemaPlanner.Core.Repositories;

public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    protected List<T> Items { get; } = new();

    public IReadOnlyList<T> GetAll() => Items.ToList();

    public T? GetById(int id) => Items.FirstOrDefault(x => x.Id == id);

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = Items.Count == 0 ? 1 : Items.Max(x => x.Id) + 1;
        Items.Add(item);
        Save();
    }

    public bool Update(T item)
    {
        int index = Items.FindIndex(x => x.Id == item.Id);
        if (index < 0)
            return false;
        Items[index] = item;
        Save();
        return true;
    }

    public bool Remove(int id)
    {
        if (Items.RemoveAll(x => x.Id == id) == 0)
            return false;
        Save();
        return true;
    }

    /// <summary>У пам'яті зберігати нічого; файловий репозиторій перевизначає.</summary>
    protected virtual void Save() { }
}
