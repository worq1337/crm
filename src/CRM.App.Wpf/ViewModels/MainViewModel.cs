using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CRM.App.Wpf.Services;

namespace CRM.App.Wpf.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ThemeService _themeService;
    private readonly UpdateCheckerService _updateChecker;
    private bool _isCheckingUpdates;
    private string _statusMessage = string.Empty;

    public MainViewModel(ThemeService themeService, UpdateCheckerService updateChecker)
    {
        _themeService = themeService;
        _updateChecker = updateChecker;
        
        ToggleThemeCommand = new RelayCommand(_ => _themeService.ToggleTheme());
        CheckUpdatesCommand = new RelayCommand(async _ => await CheckUpdatesAsync(), _ => !IsCheckingUpdates);
    }

    public string Version => "v0.1.0";

    public bool IsCheckingUpdates
    {
        get => _isCheckingUpdates;
        private set
        {
            _isCheckingUpdates = value;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public ICommand ToggleThemeCommand { get; }
    public ICommand CheckUpdatesCommand { get; }

    private async Task CheckUpdatesAsync()
    {
        try
        {
            IsCheckingUpdates = true;
            StatusMessage = "Проверка обновлений...";

            var info = await _updateChecker.CheckForUpdatesAsync();
            if (info == null)
            {
                StatusMessage = "Вы используете последнюю версию.";
                MessageBox.Show(
                    "Новых версий не найдено.",
                    "Проверка обновлений",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            StatusMessage = $"Доступна новая версия {info.Version}";

            var message = $"Найдена новая версия {info.Version}.\n\n" +
                          (string.IsNullOrWhiteSpace(info.ReleaseNotes) ? string.Empty : $"{info.ReleaseNotes}\n\n") +
                          (string.IsNullOrWhiteSpace(info.DownloadUrl) ? "Перейдите на GitHub для скачивания." : $"Скачать: {info.DownloadUrl}");

            var result = MessageBox.Show(
                message + "\n\nНачать скачивание?",
                "Обновление доступно",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (result == MessageBoxResult.Yes)
            {
                var targetDir = Path.Combine(Path.GetTempPath(), "CRM.Warehouse.Update");
                StatusMessage = "Скачивание обновления...";
                var filePath = await _updateChecker.DownloadUpdateAsync(info, targetDir);
                if (filePath == null)
                {
                    StatusMessage = "Не удалось скачать обновление.";
                    MessageBox.Show("Не удалось скачать файл обновления.", "Обновление", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                StatusMessage = $"Скачано: {filePath}";
                var launch = MessageBox.Show("Установщик скачан. Запустить сейчас?", "Обновление", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (launch == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = filePath,
                        UseShellExecute = true
                    });
                    Application.Current.Shutdown();
                }
            }
        }
        catch (Exception ex)
        {
            StatusMessage = "Не удалось проверить обновления.";
            MessageBox.Show(
                $"Ошибка при проверке обновлений: {ex.Message}",
                "Проверка обновлений",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

/// <summary>
/// Простая реализация ICommand
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(parameter);

    public void Execute(object? parameter) => _execute(parameter);
}
