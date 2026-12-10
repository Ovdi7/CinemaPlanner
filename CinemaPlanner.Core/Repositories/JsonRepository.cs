using System.Text.Encodings.Web;
using System.Text.Json;
using CinemaPlanner.Core.Models;
using Microsoft.Extensions.Logging;

namespace CinemaPlanner.Core.Repositories;

/// <summary>Репозиторій з JSON-файлом (підхід з ЛР 4) і логуванням помилок.</summary>
public class JsonRepository<T> : InMemoryRepository<T> where T : class, IEntity
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _path;
    private readonly ILogger _logger;
    private bool _writeBlocked;

    public JsonRepository(string path, ILogger logger)
    {
        _path = path;
        _logger = logger;
        Load();
    }

    private void Load()
    {
        if (!File.Exists(_path))
            return;

        try
        {
            Items.AddRange(JsonSerializer.Deserialize<List<T>>(File.ReadAllText(_path), Options) ?? new List<T>());
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            _logger.LogError(ex, "Пошкоджений файл даних {File}", Path.GetFileName(_path));
            try
            {
                File.Copy(_path, _path + ".bak", overwrite: true);
            }
            catch (Exception copyError) when (copyError is IOException or UnauthorizedAccessException)
            {
                _writeBlocked = true;
                _logger.LogCritical(copyError, "Не вдалося зберегти резервну копію, запис вимкнено");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _writeBlocked = true;
            _logger.LogError(ex, "Файл {File} недоступний, запис вимкнено", Path.GetFileName(_path));
        }
    }

    protected override void Save()
    {
        if (_writeBlocked)
        {
            _logger.LogWarning("Зміни не збережено: запис у {File} вимкнено", Path.GetFileName(_path));
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Items, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Помилка запису файлу {File}", Path.GetFileName(_path));
        }
    }
}
