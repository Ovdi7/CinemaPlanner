using System.Windows.Input;
using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Services;

namespace CinemaPlanner.App.ViewModels;

/// <summary>Вкладка «Зали».</summary>
public class HallsViewModel : ViewModelBase
{
    private readonly HallService _service;
    private readonly StatusViewModel _status;
    private IReadOnlyList<Hall> _halls = Array.Empty<Hall>();
    private Hall? _selected;
    private string _name = string.Empty;
    private string _capacity = string.Empty;

    public HallsViewModel(HallService service, StatusViewModel status)
    {
        _service = service;
        _status = status;
        AddCommand = new RelayCommand(() => Save(null));
        UpdateCommand = new RelayCommand(() => Save(Selected!.Id), () => Selected is not null);
        DeleteCommand = new RelayCommand(Delete, () => Selected is not null);
        Refresh();
    }

    public event Action? Changed;

    public ICommand AddCommand { get; }
    public ICommand UpdateCommand { get; }
    public ICommand DeleteCommand { get; }

    public IReadOnlyList<Hall> Halls
    {
        get => _halls;
        private set => SetProperty(ref _halls, value);
    }

    public Hall? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value) || value is null)
                return;
            Name = value.Name;
            Capacity = value.Capacity.ToString();
        }
    }

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Capacity { get => _capacity; set => SetProperty(ref _capacity, value); }

    public void Refresh() => Halls = _service.GetAll();

    private void Save(int? id)
    {
        if (!int.TryParse(Capacity, out int capacity))
        {
            _status.InputError("Місткість має бути цілим числом.");
            return;
        }

        Apply(id is null ? _service.Add(Name, capacity) : _service.Update(id.Value, Name, capacity));
    }

    private void Delete() => Apply(_service.Remove(Selected!.Id));

    private void Apply(OperationResult result)
    {
        if (!_status.Show(result))
            return;
        Selected = null;
        Name = Capacity = string.Empty;
        Refresh();
        Changed?.Invoke();
    }
}
