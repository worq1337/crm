using System;
using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using CRM.Data;
using CRM.Services;
using CRM.Infrastructure;
using CRM.App.Wpf.Services;
using CRM.Domain.Interfaces;

namespace CRM.App.Wpf;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public App()
    {
        // Самая ранняя обработка ошибок
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CRM_ERROR.txt");
            File.WriteAllText(logPath, $"CRITICAL ERROR:\n{ex?.Message}\n\n{ex?.StackTrace}");
            MessageBox.Show($"Критическая ошибка (см. файл на рабочем столе CRM_ERROR.txt):\n\n{ex?.Message}", 
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        };

        DispatcherUnhandledException += (s, args) =>
        {
            var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CRM_ERROR.txt");
            File.WriteAllText(logPath, $"DISPATCHER ERROR:\n{args.Exception.Message}\n\n{args.Exception.StackTrace}");
            MessageBox.Show($"Ошибка (см. файл на рабочем столе CRM_ERROR.txt):\n\n{args.Exception.Message}", 
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // ПЕРВАЯ линия защиты - показать ошибку любой ценой
        try
        {
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CRM_ERROR.txt");
            File.WriteAllText(logPath, $"STARTUP ERROR:\n{ex.Message}\n\n{ex.StackTrace}");
            MessageBox.Show($"Ошибка в base.OnStartup (см. CRM_ERROR.txt на рабочем столе):\n{ex.Message}", 
                "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            Environment.Exit(1);
        }

        try
        {
            // Настройка Serilog
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "CRM");
            Directory.CreateDirectory(appDataPath);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    Path.Combine(appDataPath, "logs", "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: 5242880, // 5MB
                    retainedFileCountLimit: 5)
                .CreateLogger();

            Log.Information("Приложение запущено");

            // Настройка DI
            Log.Information("Настройка DI...");
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // Инициализация БД
            Log.Information("Инициализация БД...");
            var dbContext = _serviceProvider.GetRequiredService<WarehouseDbContext>();
            dbContext.Database.Migrate();
            
            Log.Information("Настройка SQLite PRAGMA...");
            dbContext.ConfigureSqlitePragmas();
            
            Log.Information("Настройка FTS5...");
            dbContext.SetupFullTextSearch();
            
            // Проверка целостности БД
            Log.Information("Проверка целостности БД...");
            var isIntegrityOk = dbContext.CheckIntegrity();
            Log.Information($"Целостность БД: {isIntegrityOk}");

            // Заполнение тестовыми данными (если БД пустая)
            Log.Information("Заполнение тестовыми данными...");
            var seeder = new DatabaseSeeder(dbContext);
            seeder.Seed();

            // НЕ применяем тему - используем встроенную
            Log.Information("Пропускаем применение темы (используем встроенную)...");

            // Запуск главного окна
            Log.Information("Запуск главного окна...");
            var mainWindow = _serviceProvider.GetRequiredService<Views.MainWindow>();
            mainWindow.Show();
            
            Log.Information("Приложение успешно запущено");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Критическая ошибка при запуске приложения");
            MessageBox.Show(
                $"Не удалось запустить приложение:\n\n{ex.Message}\n\n{ex.StackTrace}\n\nПодробности в логах: %AppData%\\CRM\\logs",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // DbContext
        services.AddDbContext<WarehouseDbContext>();

        // Infrastructure
        services.AddSingleton<SettingsService>();
        services.AddSingleton<IAppSettings>(sp => sp.GetRequiredService<SettingsService>());
        services.AddSingleton<BackupService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<UpdateCheckerService>();

        // Services
        services.AddScoped<ProductService>();
        services.AddScoped<AliasService>();
        services.AddScoped<InventoryService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<BomService>();
        services.AddScoped<SearchService>();

        // ViewModels
        services.AddTransient<ViewModels.MainViewModel>();

        // Views
        services.AddTransient<Views.MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Создание резервной копии при выходе
        var backupService = _serviceProvider?.GetService<BackupService>();
        if (backupService != null && backupService.ShouldCreateAutoBackup())
        {
            backupService.CreateBackup();
        }

        Log.Information("Приложение завершено");
        Log.CloseAndFlush();

        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
