# CinemaPlanner (мініпроєкт, ЛР 6–8, варіант 9 «Кінотеатр»)

Потрібен .NET 8 SDK (Windows).

    dotnet run --project CinemaPlanner.App     (запуск застосунку)
    dotnet test CinemaPlanner.sln              (модульні тести)

- CinemaPlanner.Core  – моделі, репозиторії, бізнес-правила, файловий логер
- CinemaPlanner.App   – WPF (MVVM), DI, стилі
- CinemaPlanner.Tests – тести xUnit

Дані та журнал створюються поруч із виконуваним файлом: data/ та logs/cinema.log.
