using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Services;

namespace CinemaPlanner.App;

/// <summary>Початкові дані для першого запуску.</summary>
public class DemoData
{
    private readonly FilmService _films;
    private readonly HallService _halls;
    private readonly ScheduleService _schedule;

    public DemoData(FilmService films, HallService halls, ScheduleService schedule)
    {
        _films = films;
        _halls = halls;
        _schedule = schedule;
    }

    public void SeedIfEmpty()
    {
        if (_films.Search().Count > 0 || _halls.GetAll().Count > 0)
            return;

        _halls.Add("Червона зала", 120);
        _halls.Add("Синя зала", 60);
        _films.Add(new FilmData(FilmKind.Movie, "Дюна: частина друга", 166, "Дені Вільнев", 12));
        _films.Add(new FilmData(FilmKind.Movie, "Джокер", 122, "Тодд Філліпс", 18));
        _films.Add(new FilmData(FilmKind.Documentary, "Наша планета", 90, "Природа"));
        _films.Add(new FilmData(FilmKind.Cartoon, "Мавка. Лісова пісня", 99, "Animagrad"));

        // Найближчий понеділок, щоб правила для документальних фільмів виконувались.
        DateTime day = DateTime.Today.AddDays(1);
        while (day.DayOfWeek != DayOfWeek.Monday)
            day = day.AddDays(1);

        int Film(string title) => _films.Search(title)[0].Id;
        int Hall(string name) => _halls.GetAll().First(h => h.Name == name).Id;

        _schedule.Add(Film("Мавка"), Hall("Синя зала"), day.AddHours(10), 120);
        _schedule.Add(Film("Наша планета"), Hall("Синя зала"), day.AddHours(13), 100);
        _schedule.Add(Film("Дюна"), Hall("Червона зала"), day.AddHours(16), 180);
        _schedule.Add(Film("Джокер"), Hall("Червона зала"), day.AddHours(20), 160);
    }
}
