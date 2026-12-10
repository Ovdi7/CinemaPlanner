using System.Windows;
using CinemaPlanner.App.ViewModels;

namespace CinemaPlanner.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
