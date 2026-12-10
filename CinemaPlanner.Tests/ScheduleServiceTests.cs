using CinemaPlanner.Core.Models;
using Microsoft.Extensions.Logging;
using Xunit;
using static CinemaPlanner.Tests.TestCinema;

namespace CinemaPlanner.Tests;

public class ScheduleServiceTests
{
    private readonly TestCinema _cinema = new();

    [Fact]
    public void Add_ValidSession_IsSavedAndLogged()
    {
        var result = _cinema.Schedule.Add(1, 1, At(12), 150);

        Assert.True(result.Success);
        Assert.Single(_cinema.Sessions.GetAll());
        Assert.Contains(_cinema.Log.Entries, e => e.Level == LogLevel.Information);
    }

    [Theory]
    [InlineData(14, 14, false)] // перерва 14 хв замість 15
    [InlineData(14, 15, true)]  // рівно 15 хв на прибирання
    public void Add_RequiresCleaningBreak(int hour, int minute, bool expected)
    {
        _cinema.Schedule.Add(1, 1, At(12), 150); // зала зайнята 12:00–14:00

        Assert.Equal(expected, _cinema.Schedule.Add(1, 1, At(hour, minute), 150).Success);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(1000.01)]
    public void Add_InvalidPrice_IsRejectedAndLogged(double price)
    {
        var result = _cinema.Schedule.Add(1, 1, At(12), (decimal)price);

        Assert.False(result.Success);
        Assert.Empty(_cinema.Sessions.GetAll());
        Assert.Contains(_cinema.Log.Entries, e => e.Level == LogLevel.Warning);
    }

    [Fact]
    public void Add_InThePast_IsRejected() =>
        Assert.False(_cinema.Schedule.Add(1, 1, new DateTime(2026, 11, 30, 12, 0, 0), 150).Success);

    [Fact]
    public void Add_UnknownFilm_IsRejected() =>
        Assert.False(_cinema.Schedule.Add(99, 1, At(12), 150).Success);

    [Theory]
    [InlineData(22, 0, true)]  // закінчення рівно опівночі
    [InlineData(22, 1, false)]
    public void Add_MustEndBeforeMidnight(int hour, int minute, bool expected) =>
        Assert.Equal(expected, _cinema.Schedule.Add(1, 1, At(hour, minute), 150).Success);

    [Theory]
    [InlineData(17, false)]
    [InlineData(18, true)]
    public void Add_AdultMovie_OnlyFromSixPm(int hour, bool expected)
    {
        _cinema.Films.Add(new Movie { Title = "Джокер", RunningMinutes = 120, AgeLimit = 18 });

        Assert.Equal(expected, _cinema.Schedule.Add(2, 1, At(hour), 150).Success);
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    [InlineData(0, false)]
    public void SellTickets_RespectsCapacity(int count, bool expected)
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);

        Assert.Equal(expected, _cinema.Schedule.SellTickets(1, count).Success);
    }

    [Fact]
    public void Remove_SessionWithSoldTickets_IsRejected()
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);
        _cinema.Schedule.SellTickets(1, 2);

        Assert.False(_cinema.Schedule.Remove(1).Success);
        Assert.Equal(300, _cinema.Schedule.GetSchedule().Single().Revenue);
    }

    [Fact]
    public void Update_DoesNotConflictWithItself()
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);

        Assert.True(_cinema.Schedule.Update(1, 1, 1, At(12, 30), 170).Success);
        Assert.Equal(At(12, 30), _cinema.Schedule.GetSchedule().Single().Start);
    }

    [Fact]
    public void GetSchedule_FiltersByDayAndTitle()
    {
        _cinema.Schedule.Add(1, 1, At(12), 150);
        _cinema.Schedule.Add(1, 1, At(12).AddDays(1), 150);

        Assert.Single(_cinema.Schedule.GetSchedule(new DateOnly(2026, 12, 7)));
        Assert.Equal(2, _cinema.Schedule.GetSchedule(text: "дюн").Count);
        Assert.Empty(_cinema.Schedule.GetSchedule(text: "мавка"));
    }
}
