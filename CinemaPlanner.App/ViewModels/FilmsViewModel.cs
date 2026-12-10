using System.Windows.Input;
using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Services;

namespace CinemaPlanner.App.ViewModels;

public record KindOption(FilmKind? Kind, string Name);

/// <summary>Вкладка «Репертуар».</summary>
public class FilmsViewModel : ViewModelBase
{
    private readonly FilmService _service;
    private readonly StatusViewModel _status;
    private IReadOnlyList<FilmEntity> _films = Array.Empty<FilmEntity>();
    private FilmEntity? _selected;
    private KindOption _kind;
    private KindOption _filterKind;
    private string _search = string.Empty;
    private string _title = string.Empty;
    private string _minutes = string.Empty;
    private string _extra = string.Empty;
    private string _age = "0";

    public FilmsViewModel(FilmService service, StatusViewModel status)
    {
        _service = service;
        _status = status;
        _kind = Kinds[0];
        _filterKind = FilterKinds[0];
        AddCommand = new RelayCommand(() => Save(null));
        UpdateCommand = new RelayCommand(() => Save(Selected!.Id), () => Selected is not null);
        DeleteCommand = new RelayCommand(Delete, () => Selected is not null);
        ClearCommand = new RelayCommand(Clear);
        Refresh();
    }

    /// <summary>Повідомляє інші вкладки про зміну репертуару.</summary>
    public event Action? Changed;

    public KindOption[] Kinds { get; } =
    {
        new(FilmKind.Movie, "Фільм"),
        new(FilmKind.Documentary, "Документальний"),
        new(FilmKind.Cartoon, "Мультфільм"),
    };

    public KindOption[] FilterKinds { get; } =
    {
        new(null, "Усі типи"),
        new(FilmKind.Movie, "Фільм"),
        new(FilmKind.Documentary, "Документальний"),
        new(FilmKind.Cartoon, "Мультфільм"),
    };

    public ICommand AddCommand { get; }
    public ICommand UpdateCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ClearCommand { get; }

    public IReadOnlyList<FilmEntity> Films
    {
        get => _films;
        private set => SetProperty(ref _films, value);
    }

    public FilmEntity? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value) && value is not null)
                Fill(value);
        }
    }

    public string Search
    {
        get => _search;
        set { if (SetProperty(ref _search, value)) Refresh(); }
    }

    public KindOption FilterKind
    {
        get => _filterKind;
        set { if (SetProperty(ref _filterKind, value)) Refresh(); }
    }

    public KindOption Kind
    {
        get => _kind;
        set
        {
            if (!SetProperty(ref _kind, value))
                return;
            OnPropertyChanged(nameof(ExtraLabel));
            OnPropertyChanged(nameof(IsMovie));
        }
    }

    public bool IsMovie => Kind.Kind == FilmKind.Movie;

    public string ExtraLabel => Kind.Kind switch
    {
        FilmKind.Movie => "Режисер",
        FilmKind.Documentary => "Тема",
        _ => "Студія",
    };

    public string Title
    {
        get => _title;
        set
        {
            if (SetProperty(ref _title, value))
                SetError(nameof(Title), string.IsNullOrWhiteSpace(value) ? "Введіть назву." : null);
        }
    }

    public string Minutes
    {
        get => _minutes;
        set
        {
            if (SetProperty(ref _minutes, value))
                SetError(nameof(Minutes),
                    int.TryParse(value, out int m) && m is >= 1 and <= FilmService.MaxMinutes
                        ? null
                        : $"Від 1 до {FilmService.MaxMinutes} хвилин.");
        }
    }

    public string Extra
    {
        get => _extra;
        set => SetProperty(ref _extra, value);
    }

    public string Age
    {
        get => _age;
        set => SetProperty(ref _age, value);
    }

    public void Refresh() => Films = _service.Search(Search, FilterKind.Kind);

    private void Save(int? id)
    {
        if (!int.TryParse(Minutes, out int minutes))
        {
            _status.InputError("Тривалість має бути цілим числом.");
            return;
        }

        int age = 0;
        if (IsMovie && !int.TryParse(Age, out age))
        {
            _status.InputError("Вікове обмеження має бути цілим числом.");
            return;
        }

        var data = new FilmData(Kind.Kind!.Value, Title, minutes, Extra, age);
        OperationResult result = id is null ? _service.Add(data) : _service.Update(id.Value, data);
        if (!_status.Show(result))
            return;

        Clear();
        Refresh();
        Changed?.Invoke();
    }

    private void Delete()
    {
        if (!_status.Show(_service.Remove(Selected!.Id)))
            return;
        Clear();
        Refresh();
        Changed?.Invoke();
    }

    private void Fill(FilmEntity film)
    {
        Kind = Kinds.First(k => k.Kind == film.Kind);
        Title = film.Title;
        Minutes = film.RunningMinutes.ToString();
        Age = film is Movie movie ? movie.AgeLimit.ToString() : "0";
        Extra = film switch
        {
            Movie m => m.Director,
            Documentary d => d.Topic,
            Cartoon c => c.Studio,
            _ => string.Empty,
        };
    }

    private void Clear()
    {
        Selected = null;
        _title = _minutes = _extra = string.Empty;
        _age = "0";
        foreach (string property in new[] { nameof(Title), nameof(Minutes), nameof(Extra), nameof(Age) })
        {
            SetError(property, null);
            OnPropertyChanged(property);
        }
    }
}
