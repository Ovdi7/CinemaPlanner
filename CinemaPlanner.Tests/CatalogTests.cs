using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using CinemaPlanner.Core.Services;
using Microsoft.Extensions.Logging;
using Xunit;
using static CinemaPlanner.Tests.TestCinema;

namespace CinemaPlanner.Tests;

public class CatalogTests
{
    private readonly TestCinema _cinema = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(300, true)]
    [InlineData(0, false)]
    [InlineData(301, false)]
    public void AddFilm_ChecksDurationBounds(int minutes, bool expected)
    {
        var data = new FilmData(FilmKind.Cartoon, "Мавка", minutes, "Animagrad");

        Assert.Equal(expected, _cinema.FilmService.Add(data).Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("дюна")] // дублікат без урахування регістру
    public void AddFilm_InvalidTitle_IsRejected(string title) =>
        Assert.False(_cinema.FilmService.Add(new FilmData(FilmKind.Movie, title, 100, "X")).Success);

    [Fact]
    public void Remove_FilmOrHallWithSessions_IsRejected()
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);

        Assert.False(_cinema.FilmService.Remove(1).Success);
        Assert.False(_cinema.HallService.Remove(1).Success);
    }

    [Fact]
    public void UpdateFilm_ThatBreaksSchedule_IsRejected()
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);
        _cinema.Schedule.Add(1, 1, At(14, 15), 150);

        var longer = new FilmData(FilmKind.Movie, "Дюна", 200, "Вільнев");

        Assert.False(_cinema.FilmService.Update(1, longer).Success);
        Assert.Equal(110, _cinema.Films.GetById(1)!.RunningMinutes);
    }

    [Fact]
    public void Search_FiltersByKind()
    {
        _cinema.FilmService.Add(new FilmData(FilmKind.Cartoon, "Мавка", 99, "Animagrad"));

        Assert.Equal("Мавка", _cinema.FilmService.Search(kind: FilmKind.Cartoon).Single().Title);
    }

    [Theory]
    [InlineData("Синя", 500, true)]
    [InlineData("Синя", 501, false)]
    [InlineData("Червона", 30, false)]
    public void AddHall_ValidatesData(string name, int capacity, bool expected) =>
        Assert.Equal(expected, _cinema.HallService.Add(name, capacity).Success);

    [Fact]
    public void JsonRepository_KeepsDerivedTypes_AndSurvivesCorruption()
    {
        string folder = Directory.CreateTempSubdirectory("cinema-tests-").FullName;
        string path = Path.Combine(folder, "films.json");
        var log = new ListLogger<CatalogTests>();
        try
        {
            new JsonRepository<FilmEntity>(path, log).Add(new Cartoon { Title = "Мавка", RunningMinutes = 99 });
            Assert.IsType<Cartoon>(new JsonRepository<FilmEntity>(path, log).GetAll().Single());

            File.WriteAllText(path, "{ пошкоджено");
            Assert.Empty(new JsonRepository<FilmEntity>(path, log).GetAll());
            Assert.True(File.Exists(path + ".bak"));
            Assert.Contains(log.Entries, e => e.Level == LogLevel.Error);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
