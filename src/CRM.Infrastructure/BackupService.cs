using Serilog;

namespace CRM.Infrastructure;

/// <summary>
/// Сервис для создания резервных копий базы данных
/// </summary>
public class BackupService
{
    private readonly string _dbPath;
    private readonly string _backupBasePath;
    private readonly SettingsService _settingsService;

    public BackupService(SettingsService settingsService)
    {
        _settingsService = settingsService;

        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CRM");
        
        _dbPath = Path.Combine(appDataPath, "warehouse.db");
        _backupBasePath = Path.Combine(appDataPath, "backups");
        
        Directory.CreateDirectory(_backupBasePath);
    }

    /// <summary>
    /// Создать резервную копию базы данных
    /// </summary>
    public string? CreateBackup()
    {
        if (!File.Exists(_dbPath))
        {
            Log.Warning("База данных не найдена для резервного копирования");
            return null;
        }

        try
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var backupDir = Path.Combine(_backupBasePath, timestamp);
            Directory.CreateDirectory(backupDir);

            var backupFilePath = Path.Combine(backupDir, "warehouse.db");
            File.Copy(_dbPath, backupFilePath, overwrite: true);

            // Также копируем WAL и SHM файлы если они существуют
            var walPath = _dbPath + "-wal";
            if (File.Exists(walPath))
            {
                File.Copy(walPath, Path.Combine(backupDir, "warehouse.db-wal"), overwrite: true);
            }

            var shmPath = _dbPath + "-shm";
            if (File.Exists(shmPath))
            {
                File.Copy(shmPath, Path.Combine(backupDir, "warehouse.db-shm"), overwrite: true);
            }

            Log.Information($"Резервная копия создана: {backupDir}");

            // Удалить старые резервные копии
            CleanupOldBackups();

            return backupDir;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка создания резервной копии");
            return null;
        }
    }

    /// <summary>
    /// Удалить старые резервные копии
    /// </summary>
    private void CleanupOldBackups()
    {
        try
        {
            var backupDirs = Directory.GetDirectories(_backupBasePath)
                .OrderByDescending(d => d)
                .ToList();

            var maxCount = _settingsService.MaxBackupCount;
            if (backupDirs.Count > maxCount)
            {
                var toDelete = backupDirs.Skip(maxCount);
                foreach (var dir in toDelete)
                {
                    Directory.Delete(dir, recursive: true);
                    Log.Information($"Удалена старая резервная копия: {dir}");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка очистки старых резервных копий");
        }
    }

    /// <summary>
    /// Восстановить базу данных из резервной копии
    /// </summary>
    public bool RestoreBackup(string backupDir)
    {
        try
        {
            var backupFilePath = Path.Combine(backupDir, "warehouse.db");
            if (!File.Exists(backupFilePath))
            {
                Log.Error($"Резервная копия не найдена: {backupFilePath}");
                return false;
            }

            // Создать резервную копию текущей БД перед восстановлением
            var currentBackup = CreateBackup();
            if (currentBackup == null)
            {
                Log.Warning("Не удалось создать резервную копию текущей БД перед восстановлением");
            }

            // Восстановить файлы
            File.Copy(backupFilePath, _dbPath, overwrite: true);

            var walBackupPath = Path.Combine(backupDir, "warehouse.db-wal");
            if (File.Exists(walBackupPath))
            {
                File.Copy(walBackupPath, _dbPath + "-wal", overwrite: true);
            }

            var shmBackupPath = Path.Combine(backupDir, "warehouse.db-shm");
            if (File.Exists(shmBackupPath))
            {
                File.Copy(shmBackupPath, _dbPath + "-shm", overwrite: true);
            }

            Log.Information($"База данных восстановлена из: {backupDir}");
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка восстановления базы данных");
            return false;
        }
    }

    /// <summary>
    /// Получить список доступных резервных копий
    /// </summary>
    public List<BackupInfo> GetBackups()
    {
        var backups = new List<BackupInfo>();

        try
        {
            var backupDirs = Directory.GetDirectories(_backupBasePath)
                .OrderByDescending(d => d);

            foreach (var dir in backupDirs)
            {
                var dirName = Path.GetFileName(dir);
                var dbFile = Path.Combine(dir, "warehouse.db");

                if (File.Exists(dbFile))
                {
                    var fileInfo = new FileInfo(dbFile);
                    backups.Add(new BackupInfo
                    {
                        DirectoryName = dirName,
                        FullPath = dir,
                        CreatedAt = fileInfo.CreationTime,
                        SizeBytes = fileInfo.Length
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка получения списка резервных копий");
        }

        return backups;
    }

    /// <summary>
    /// Проверить необходимость автоматического резервного копирования
    /// </summary>
    public bool ShouldCreateAutoBackup()
    {
        if (!_settingsService.AutoBackupEnabled)
        {
            return false;
        }

        var backups = GetBackups();
        if (backups.Count == 0)
        {
            return true;
        }

        var latestBackup = backups.First();
        var daysSinceLastBackup = (DateTime.Now - latestBackup.CreatedAt).TotalDays;

        return daysSinceLastBackup >= _settingsService.AutoBackupIntervalDays;
    }
}

/// <summary>
/// Информация о резервной копии
/// </summary>
public class BackupInfo
{
    public string DirectoryName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }

    public string SizeFormatted => FormatBytes(SizeBytes);

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

