using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CRM.App.Wpf.ViewModels;

namespace CRM.App.Wpf.Views.Warehouse;

public partial class WarehouseWindow : Window, INotifyPropertyChanged
{
    private bool _isMenuOpen = false;
    private object? _currentView;

    public ICommand ToggleMenuCommand { get; }
    public ICommand CloseMenuCommand { get; }

    public WarehouseWindow()
    {
        ToggleMenuCommand = new RelayCommand(_ => ToggleMenu());
        CloseMenuCommand = new RelayCommand(_ => CloseMenu(), _ => _isMenuOpen);
        
        InitializeComponent();
        DataContext = this;
        
        // По умолчанию открываем дэшборд
        ShowDashboard();
    }

    public object? CurrentView
    {
        get => _currentView;
        private set
        {
            _currentView = value;
            OnPropertyChanged();
        }
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e)
    {
        ShowDashboard();
        CloseMenu();
    }

    private void Products_Click(object sender, RoutedEventArgs e)
    {
        ShowProducts();
        CloseMenu();
    }

    private void ShowDashboard()
    {
        // Создать и показать дэшборд
        CurrentView = new DashboardView();
        
        // Подсветить активный пункт меню
        DashboardMenuItem.Background = (System.Windows.Media.Brush)FindResource("AccentBrush");
        DashboardMenuItem.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.White);
        ProductsMenuItem.ClearValue(BackgroundProperty);
        ProductsMenuItem.ClearValue(ForegroundProperty);
    }

    private void ShowProducts()
    {
        // Создать и показать управление товарами
        CurrentView = new ProductManagementView();
        
        // Подсветить активный пункт меню
        ProductsMenuItem.Background = (System.Windows.Media.Brush)FindResource("AccentBrush");
        ProductsMenuItem.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.White);
        DashboardMenuItem.ClearValue(BackgroundProperty);
        DashboardMenuItem.ClearValue(ForegroundProperty);
    }

    private void ToggleMenu()
    {
        if (_isMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    private void OpenMenu()
    {
        _isMenuOpen = true;
        Overlay.Visibility = Visibility.Visible;
        BurgerMenu.Visibility = Visibility.Visible;
        
        // Анимация появления
        var animation = new DoubleAnimation
        {
            From = -300,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(250),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        
        var transform = new TranslateTransform();
        BurgerMenu.RenderTransform = transform;
        transform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animation);
        RefreshMenuCommands();
    }

    private void CloseMenu()
    {
        if (!_isMenuOpen)
        {
            return;
        }
        
        _isMenuOpen = false;
        
        // Анимация исчезновения
        var animation = new DoubleAnimation
        {
            From = 0,
            To = -300,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        
        animation.Completed += (s, e) =>
        {
            BurgerMenu.Visibility = Visibility.Collapsed;
            Overlay.Visibility = Visibility.Collapsed;
        };
        
        var transform = BurgerMenu.RenderTransform as TranslateTransform;
        if (transform == null)
        {
            transform = new TranslateTransform();
            BurgerMenu.RenderTransform = transform;
        }
        transform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animation);
        RefreshMenuCommands();
    }

    private void Overlay_Click(object sender, MouseButtonEventArgs e)
    {
        CloseMenu();
    }

    private void BackToMain_Click(object sender, RoutedEventArgs e)
    {
        var settingsService = new Infrastructure.SettingsService();
        var themeService = new Services.ThemeService(settingsService);
        var updateChecker = new Services.UpdateCheckerService();
        var mainWindow = new MainWindow(new MainViewModel(themeService, updateChecker));
        mainWindow.Show();
        this.Close();
    }

    private void RefreshMenuCommands()
    {
        CommandManager.InvalidateRequerySuggested();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
