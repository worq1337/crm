using System.Text.Json;
using CRM.Domain.Interfaces;

namespace CRM.Infrastructure;

/// <summary>
/// Сервис для работы с настройками приложения
/// </summary>
public class SettingsService : IAppSettings
{
    private readonly string _settingsPath;
    private AppSettings _settings;

    public SettingsService()
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CRM");
        Directory.CreateDirectory(appDataPath);
        
        _settingsPath = Path.Combine(appDataPath, "settings.json");
        _settings = LoadSettings();
    }

    /// <summary>
    /// Загрузить настройки из файла
    /// </summary>
    private AppSettings LoadSettings()
    {
        if (File.Exists(_settingsPath))
        {
            try
            {
                var json = File.ReadAllText(_settingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                return settings ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        return new AppSettings();
    }

    /// <summary>
    /// Сохранить настройки в файл
    /// </summary>
    public void SaveSettings()
    {
        try
        {
            var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            // Логируем ошибку, но не падаем
            Console.WriteLine($"Ошибка сохранения настроек: {ex.Message}");
        }
    }

    // Свойства настроек

    /// <summary>
    /// Тема приложения
    /// </summary>
    public Theme Theme
    {
        get => _settings.Theme;
        set
        {
            _settings.Theme = value;
            SaveSettings();
        }
    }

    /// <summary>
    /// Включено ли резервирование
    /// </summary>
    public bool ReservationEnabled
    {
        get => _settings.ReservationEnabled;
        set
        {
            _settings.ReservationEnabled = value;
            SaveSettings();
        }
    }

    /// <summary>
    /// Автоматическое создание резервных копий
    /// </summary>
    public bool AutoBackupEnabled
    {
        get => _settings.AutoBackupEnabled;
        set
        {
            _settings.AutoBackupEnabled = value;
            SaveSettings();
        }
    }

    /// <summary>
    /// Интервал автоматического резервного копирования (в днях)
    /// </summary>
    public int AutoBackupIntervalDays
    {
        get => _settings.AutoBackupIntervalDays;
        set
        {
            _settings.AutoBackupIntervalDays = value;
            SaveSettings();
        }
    }

    /// <summary>
    /// Максимальное количество хранимых резервных копий
    /// </summary>
    public int MaxBackupCount
    {
        get => _settings.MaxBackupCount;
        set
        {
            _settings.MaxBackupCount = value;
            SaveSettings();
        }
    }
}

/// <summary>
/// Настройки приложения
/// </summary>
public class AppSettings
{
    public Theme Theme { get; set; } = Theme.Light;
    public bool ReservationEnabled { get; set; } = true;
    public bool AutoBackupEnabled { get; set; } = true;
    public int AutoBackupIntervalDays { get; set; } = 1;
    public int MaxBackupCount { get; set; } = 10;
}

/// <summary>
/// Тема приложения
/// </summary>
public enum Theme
{
    Light,
    Dark
}
