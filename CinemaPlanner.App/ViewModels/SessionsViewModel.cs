using System.Globalization;
using System.Windows.Input;
using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Services;

namespace CinemaPlanner.App.ViewModels;

/// <summary>Вкладка «Розклад і квитки».</summary>
public class SessionsViewModel : ViewModelBase
{
    private readonly ScheduleService _schedule;
    private readonly FilmService _filmService;
    private readonly HallService _hallService;
    private readonly StatusViewModel _status;

    private IReadOnlyList<SessionInfo> _sessions = Array.Empty<SessionInfo>();
    private IReadOnlyList<FilmEntity> _films = Array.Empty<FilmEntity>();
    private IReadOnlyList<Hall> _halls = Array.Empty<Hall>();
    private SessionInfo? _selected;
    private FilmEntity? _film;
    private Hall? _hall;
    private DateTime? _date = DateTime.Today.AddDays(1);
    private string _time = "12:00";
    private string _price = "150";
    private string _tickets = "1";
    private DateTime? _filterDate;
    private string _search = string.Empty;
    private string _summary = string.Empty;

    public SessionsViewModel(
        ScheduleService schedule, FilmService filmService, HallService hallService, StatusViewModel status)
    {
        _schedule = schedule;
        _filmService = filmService;
        _hallService = hallService;
        _status = status;
        AddCommand = new RelayCommand(() => Save(null));
        UpdateCommand = new RelayCommand(() => Save(Selected!.Id), () => Selected is not null);
        DeleteCommand = new RelayCommand(() => Apply(_schedule.Remove(Selected!.Id)), () => Selected is not null);
        SellCommand = new RelayCommand(Sell, () => Selected is not null);
        ResetFilterCommand = new RelayCommand(() => { FilterDate = null; Search = string.Empty; });
        Refresh();
    }

    public ICommand AddCommand { get; }
    public ICommand UpdateCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SellCommand { get; }
    public ICommand ResetFilterCommand { get; }

    public IReadOnlyList<SessionInfo> Sessions
    {
        get => _sessions;
        private set => SetProperty(ref _sessions, value);
    }

    public IReadOnlyList<FilmEntity> Films
    {
        get => _films;
        private set => SetProperty(ref _films, value);
    }

    public IReadOnlyList<Hall> Halls
    {
        get => _halls;
        private set => SetProperty(ref _halls, value);
    }

    public SessionInfo? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value) || value is null)
                return;
            Film = Films.FirstOrDefault(f => f.Id == value.FilmId);
            Hall = Halls.FirstOrDefault(h => h.Id == value.HallId);
            Date = value.Start.Date;
            Time = value.Start.ToString("HH:mm", CultureInfo.InvariantCulture);
            Price = value.Price.ToString("0.##", CultureInfo.CurrentCulture);
        }
    }

    public FilmEntity? Film { get => _film; set => SetProperty(ref _film, value); }
    public Hall? Hall { get => _hall; set => SetProperty(ref _hall, value); }
    public DateTime? Date { get => _date; set => SetProperty(ref _date, value); }
    public string Time { get => _time; set => SetProperty(ref _time, value); }
    public string Price { get => _price; set => SetProperty(ref _price, value); }
    public string Tickets { get => _tickets; set => SetProperty(ref _tickets, value); }
    public string Summary { get => _summary; private set => SetProperty(ref _summary, value); }

    public DateTime? FilterDate
    {
        get => _filterDate;
        set { if (SetProperty(ref _filterDate, value)) RefreshSchedule(); }
    }

    public string Search
    {
        get => _search;
        set { if (SetProperty(ref _search, value)) RefreshSchedule(); }
    }

    /// <summary>Оновлює списки після змін на інших вкладках.</summary>
    public void Refresh()
    {
        int? filmId = Film?.Id, hallId = Hall?.Id;
        Films = _filmService.Search();
        Halls = _hallService.GetAll();
        Film = Films.FirstOrDefault(f => f.Id == filmId);
        Hall = Halls.FirstOrDefault(h => h.Id == hallId);
        RefreshSchedule();
    }

    private void RefreshSchedule()
    {
        DateOnly? day = FilterDate is { } d ? DateOnly.FromDateTime(d) : null;
        Sessions = _schedule.GetSchedule(day, Search);
        Summary = $"Сеансів: {Sessions.Count}; продано квитків: {Sessions.Sum(s => s.Sold)}; " +
                  $"виручка: {Sessions.Sum(s => s.Revenue):0.##} грн";
    }

    private void Save(int? id)
    {
        if (Film is null || Hall is null || Date is null)
        {
            _status.InputError("Виберіть фільм, залу та дату.");
            return;
        }

        if (!TimeOnly.TryParseExact(Time.Trim(), "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out TimeOnly time))
        {
            _status.InputError("Час вкажіть у форматі ГГ:ХХ, наприклад 18:30.");
            return;
        }

        if (!decimal.TryParse(Price.Replace('.', ','), out decimal price))
        {
            _status.InputError("Ціна має бути числом.");
            return;
        }

        DateTime start = Date.Value.Date + time.ToTimeSpan();
        Apply(id is null
            ? _schedule.Add(Film.Id, Hall.Id, start, price)
            : _schedule.Update(id.Value, Film.Id, Hall.Id, start, price));
    }

    private void Sell()
    {
        if (!int.TryParse(Tickets, out int count))
        {
            _status.InputError("Кількість квитків має бути цілим числом.");
            return;
        }

        Apply(_schedule.SellTickets(Selected!.Id, count));
    }

    private void Apply(OperationResult result)
    {
        if (!_status.Show(result))
            return;
        int? selectedId = Selected?.Id;
        RefreshSchedule();
        Selected = Sessions.FirstOrDefault(s => s.Id == selectedId);
    }
}
