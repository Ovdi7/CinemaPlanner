using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using CinemaPlanner.App.ViewModels;
using CinemaPlanner.Core.Logging;
using CinemaPlanner.Core.Models;
using CinemaPlanner.Core.Repositories;
using CinemaPlanner.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.App;

public partial class App : Application
{
    private ServiceProvider? _services;
    private ILogger<App>? _logger;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Українські формати дат у коді та в елементах керування.
        var culture = new CultureInfo("uk-UA");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        _services = ConfigureServices(AppContext.BaseDirectory);
        _logger = _services.GetRequiredService<ILogger<App>>();
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            _logger.LogInformation("Запуск застосунку CinemaPlanner");
            _services.GetRequiredService<DemoData>().SeedIfEmpty();
            _services.GetRequiredService<MainWindow>().Show();
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Не вдалося запустити застосунок");
            MessageBox.Show(ex.Message, "Помилка запуску", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>Реєстрація всіх залежностей.</summary>
    private static ServiceProvider ConfigureServices(string baseDirectory)
    {
        var services = new ServiceCollection();

        services.AddLogging(builder => builder
            .SetMinimumLevel(LogLevel.Information)
            .AddDebug()
            .AddProvider(new FileLoggerProvider(Path.Combine(baseDirectory, "logs", "cinema.log"))));

        AddRepository<FilmEntity>(services, Path.Combine(baseDirectory, "data", "films.json"));
        AddRepository<Hall>(services, Path.Combine(baseDirectory, "data", "halls.json"));
        AddRepository<Session>(services, Path.Combine(baseDirectory, "data", "sessions.json"));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ScheduleRules>();
        services.AddSingleton<FilmService>();
        services.AddSingleton<HallService>();
        services.AddSingleton<ScheduleService>();
        services.AddSingleton<DemoData>();

        services.AddSingleton<StatusViewModel>();
        services.AddSingleton<FilmsViewModel>();
        services.AddSingleton<SessionsViewModel>();
        services.AddSingleton<HallsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider();
    }

    private static void AddRepository<T>(IServiceCollection services, string path) where T : class, IEntity =>
        services.AddSingleton<IRepository<T>>(provider =>
            new JsonRepository<T>(path, provider.GetRequiredService<ILogger<JsonRepository<T>>>()));

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.LogCritical(e.Exception, "Критичний виняток");
        MessageBox.Show("Сталася неочікувана помилка. Подробиці записано в журнал.",
            "CinemaPlanner", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("Завершення роботи");
        _services?.Dispose();
        base.OnExit(e);
    }
}
