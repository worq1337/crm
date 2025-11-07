using CRM.Domain.Models;
using CRM.Domain.Enums;
using System.Text;

namespace CRM.Data;

/// <summary>
/// Заполнение базы данных начальными данными
/// </summary>
public class DatabaseSeeder
{
    private readonly WarehouseDbContext _context;

    public DatabaseSeeder(WarehouseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Заполнение тестовыми данными
    /// </summary>
    public void Seed()
    {
        // Проверяем, есть ли уже данные
        if (_context.ProductGroups.Any())
        {
            return; // База уже заполнена
        }

        // 1. Создаём товары

        // Рация Baofeng UV-5R
        var uv5r = new ProductGroup
        {
            Type = ProductType.Radio,
            UnifiedName = "Baofeng UV-5R",
            Brand = "Baofeng",
            Model = "UV-5R",
            Sku = "UV5R-001",
            MinStock = 5,
            Notes = "Портативная двухдиапазонная радиостанция"
        };
        _context.ProductGroups.Add(uv5r);

        // Аккумулятор
        var battery = new ProductGroup
        {
            Type = ProductType.Accessory,
            UnifiedName = "Аккумулятор 1800 mAh UV-5R",
            Brand = "Baofeng",
            Model = "BL-5",
            Sku = "ACC-BAT-001",
            MinStock = 10,
            Notes = "Литий-ионный аккумулятор 1800 mAh для UV-5R"
        };
        _context.ProductGroups.Add(battery);

        // Антенна
        var antenna = new ProductGroup
        {
            Type = ProductType.Accessory,
            UnifiedName = "Антенна SMA-F UV-5R",
            Brand = "Baofeng",
            Model = "SMA-F",
            Sku = "ACC-ANT-001",
            MinStock = 10,
            Notes = "Штатная антенна с разъёмом SMA-Female"
        };
        _context.ProductGroups.Add(antenna);

        _context.SaveChanges();

        // 2. Создаём синонимы
        var aliases = new List<ProductAlias>
        {
            // Синонимы для UV-5R
            new ProductAlias
            {
                GroupId = uv5r.Id,
                Alias = "UV5R",
                NormalizedAlias = Normalize("UV5R"),
                IsPrimary = true
            },
            new ProductAlias
            {
                GroupId = uv5r.Id,
                Alias = "рацияу5е",
                NormalizedAlias = Normalize("рацияу5е")
            },
            new ProductAlias
            {
                GroupId = uv5r.Id,
                Alias = "рация1в",
                NormalizedAlias = Normalize("рация1в")
            },

            // Синонимы для аккумулятора
            new ProductAlias
            {
                GroupId = battery.Id,
                Alias = "BL-5",
                NormalizedAlias = Normalize("BL-5"),
                IsPrimary = true
            },
            new ProductAlias
            {
                GroupId = battery.Id,
                Alias = "аккумулятор уф5р",
                NormalizedAlias = Normalize("аккумулятор уф5р")
            },

            // Синонимы для антенны
            new ProductAlias
            {
                GroupId = antenna.Id,
                Alias = "SMAF антенна UV5R",
                NormalizedAlias = Normalize("SMAF антенна UV5R"),
                IsPrimary = true
            },
            new ProductAlias
            {
                GroupId = antenna.Id,
                Alias = "антенна уф5р",
                NormalizedAlias = Normalize("антенна уф5р")
            }
        };

        _context.ProductAliases.AddRange(aliases);
        _context.SaveChanges();

        // 3. Создаём остатки
        var inventories = new List<Inventory>
        {
            new Inventory { GroupId = uv5r.Id, OnHand = 10, Reserved = 2 },
            new Inventory { GroupId = battery.Id, OnHand = 25, Reserved = 0 },
            new Inventory { GroupId = antenna.Id, OnHand = 30, Reserved = 5 }
        };

        _context.Inventories.AddRange(inventories);
        _context.SaveChanges();

        // 4. Создаём BOM связи (комплектующие для UV-5R)
        var bomLinks = new List<BomLink>
        {
            new BomLink
            {
                RadioGroupId = uv5r.Id,
                AccessoryGroupId = battery.Id,
                QuantityPerKit = 1,
                Required = true
            },
            new BomLink
            {
                RadioGroupId = uv5r.Id,
                AccessoryGroupId = antenna.Id,
                QuantityPerKit = 1,
                Required = true
            }
        };

        _context.BomLinks.AddRange(bomLinks);
        _context.SaveChanges();

        // 5. Создаём несколько тестовых транзакций
        var transactions = new List<StockTransaction>
        {
            new StockTransaction
            {
                GroupId = uv5r.Id,
                Kind = TransactionKind.IN,
                QtyChange = 15,
                Reference = "ПН-001",
                Comment = "Поступление со склада поставщика",
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },
            new StockTransaction
            {
                GroupId = uv5r.Id,
                Kind = TransactionKind.OUT,
                QtyChange = -5,
                Reference = "РН-001",
                Comment = "Отгрузка клиенту",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new StockTransaction
            {
                GroupId = battery.Id,
                Kind = TransactionKind.IN,
                QtyChange = 25,
                Reference = "ПН-002",
                Comment = "Поступление комплектующих",
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new StockTransaction
            {
                GroupId = antenna.Id,
                Kind = TransactionKind.IN,
                QtyChange = 30,
                Reference = "ПН-003",
                Comment = "Поступление антенн",
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new StockTransaction
            {
                GroupId = uv5r.Id,
                Kind = TransactionKind.RESERVE,
                QtyChange = -2,
                Reference = "ЗАК-001",
                Comment = "Резерв под заказ клиента",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new StockTransaction
            {
                GroupId = antenna.Id,
                Kind = TransactionKind.RESERVE,
                QtyChange = -5,
                Reference = "ЗАК-002",
                Comment = "Резерв под заказ",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            }
        };

        _context.StockTransactions.AddRange(transactions);
        _context.SaveChanges();
    }

    /// <summary>
    /// Нормализация строки для синонимов
    /// </summary>
    private string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        
        var s = input.Trim().ToLowerInvariant();
        s = s.Replace('ё', 'е');
        
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
        }
        
        return sb.ToString();
    }
}

