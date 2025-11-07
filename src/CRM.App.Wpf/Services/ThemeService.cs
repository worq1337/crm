using System.Windows;
using CRM.Infrastructure;

namespace CRM.App.Wpf.Services;

/// <summary>
/// Сервис для переключения тем
/// </summary>
public class ThemeService
{
    private readonly SettingsService _settingsService;

    public ThemeService(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    /// <summary>
    /// Применить тему
    /// </summary>
    public void ApplyTheme(Theme theme)
    {
        var app = Application.Current;
        if (app == null) return;

        // Найти текущий словарь темы
        var themeDict = app.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source?.OriginalString.Contains("Theme.xaml") ?? false);

        if (themeDict != null)
        {
            app.Resources.MergedDictionaries.Remove(themeDict);
        }

        // Загрузить новую тему
        var themePath = theme == Theme.Light
            ? "Resources/Themes/LightTheme.xaml"
            : "Resources/Themes/DarkTheme.xaml";

        var newThemeDict = new ResourceDictionary
        {
            Source = new Uri(themePath, UriKind.Relative)
        };

        app.Resources.MergedDictionaries.Insert(0, newThemeDict);

        // Сохранить настройку
        _settingsService.Theme = theme;
    }

    /// <summary>
    /// Переключить тему
    /// </summary>
    public void ToggleTheme()
    {
        var currentTheme = _settingsService.Theme;
        var newTheme = currentTheme == Theme.Light ? Theme.Dark : Theme.Light;
        ApplyTheme(newTheme);
    }

    /// <summary>
    /// Получить текущую тему
    /// </summary>
    public Theme GetCurrentTheme()
    {
        return _settingsService.Theme;
    }
}

