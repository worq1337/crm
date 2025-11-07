using System.Windows;

namespace CRM.App.Wpf.Views;

public partial class TestWindow : Window
{
    public TestWindow()
    {
        InitializeComponent();
    }

    private void OpenFull_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var settingsService = new Infrastructure.SettingsService();
            var themeService = new Services.ThemeService(settingsService);
            var updateChecker = new Services.UpdateCheckerService();
            var mainWindow = new MainWindow(new ViewModels.MainViewModel(themeService, updateChecker));
            mainWindow.Show();
            this.Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка открытия главного окна:\n\n{ex.Message}\n\n{ex.StackTrace}", 
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
