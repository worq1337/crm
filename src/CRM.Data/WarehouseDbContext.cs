using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using CRM.Domain.Models;
using CRM.Data.Configurations;

namespace CRM.Data;

public class WarehouseDbContext : DbContext
{
    private readonly string _dbPath;

    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();
    public DbSet<ProductAlias> ProductAliases => Set<ProductAlias>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
    public DbSet<BomLink> BomLinks => Set<BomLink>();

    public WarehouseDbContext()
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CRM");
        Directory.CreateDirectory(appDataPath);
        _dbPath = Path.Combine(appDataPath, "warehouse.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Применение конфигураций
        modelBuilder.ApplyConfiguration(new ProductGroupConfiguration());
        modelBuilder.ApplyConfiguration(new ProductAliasConfiguration());
        modelBuilder.ApplyConfiguration(new InventoryConfiguration());
        modelBuilder.ApplyConfiguration(new StockTransactionConfiguration());
        modelBuilder.ApplyConfiguration(new BomLinkConfiguration());
    }

    /// <summary>
    /// Включение WAL режима и других PRAGMA настроек
    /// </summary>
    public void ConfigureSqlitePragmas()
    {
        var connection = Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        
        if (!wasOpen)
            connection.Open();

        try
        {
            using var command = connection.CreateCommand();
            
            // WAL режим для устойчивости к сбоям и высокой конкуррентности
            command.CommandText = "PRAGMA journal_mode = WAL;";
            command.ExecuteNonQuery();

            // Включить проверку внешних ключей
            command.CommandText = "PRAGMA foreign_keys = ON;";
            command.ExecuteNonQuery();

            // Режим синхронизации
            command.CommandText = "PRAGMA synchronous = NORMAL;";
            command.ExecuteNonQuery();
        }
        finally
        {
            if (!wasOpen && connection.State == System.Data.ConnectionState.Open)
                connection.Close();
        }
    }

    /// <summary>
    /// Проверка целостности базы данных
    /// </summary>
    public bool CheckIntegrity()
    {
        try
        {
            var connection = Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
                connection.Open();

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA integrity_check;";
                
                var result = command.ExecuteScalar()?.ToString();
                return result == "ok";
            }
            finally
            {
                if (!wasOpen && connection.State == System.Data.ConnectionState.Open)
                    connection.Close();
            }
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Создание FTS5 таблицы и триггеров для синонимов
    /// </summary>
    public void SetupFullTextSearch()
    {
        var connection = Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        
        if (!wasOpen)
            connection.Open();

        try
        {
            using var command = connection.CreateCommand();

        // Создание виртуальной FTS5 таблицы
        command.CommandText = @"
            CREATE VIRTUAL TABLE IF NOT EXISTS fts_aliases 
            USING fts5(alias, content='product_aliases', content_rowid='Id');
        ";
        command.ExecuteNonQuery();

        // Триггер на INSERT
        command.CommandText = @"
            CREATE TRIGGER IF NOT EXISTS product_aliases_ai 
            AFTER INSERT ON product_aliases 
            BEGIN
                INSERT INTO fts_aliases(rowid, alias) 
                VALUES (new.Id, new.Alias);
            END;
        ";
        command.ExecuteNonQuery();

        // Триггер на DELETE
        command.CommandText = @"
            CREATE TRIGGER IF NOT EXISTS product_aliases_ad 
            AFTER DELETE ON product_aliases 
            BEGIN
                INSERT INTO fts_aliases(fts_aliases, rowid, alias) 
                VALUES ('delete', old.Id, old.Alias);
            END;
        ";
        command.ExecuteNonQuery();

            // Триггер на UPDATE
            command.CommandText = @"
                CREATE TRIGGER IF NOT EXISTS product_aliases_au 
                AFTER UPDATE ON product_aliases 
                BEGIN
                    INSERT INTO fts_aliases(fts_aliases, rowid, alias) 
                    VALUES ('delete', old.Id, old.Alias);
                    INSERT INTO fts_aliases(rowid, alias) 
                    VALUES (new.Id, new.Alias);
                END;
            ";
            command.ExecuteNonQuery();
        }
        finally
        {
            if (!wasOpen && connection.State == System.Data.ConnectionState.Open)
                connection.Close();
        }
    }
}

