using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CRM.Services;

/// <summary>
/// Сервис для работы с остатками
/// </summary>
public class InventoryService
{
    private readonly WarehouseDbContext _context;

    public InventoryService(WarehouseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получить остатки по товару
    /// </summary>
    public async Task<Inventory?> GetInventoryAsync(int groupId)
    {
        return await _context.Inventories.FindAsync(groupId);
    }

    /// <summary>
    /// Получить все остатки
    /// </summary>
    public async Task<List<Inventory>> GetAllInventoriesAsync()
    {
        return await _context.Inventories
            .Include(i => i.ProductGroup)
            .ToListAsync();
    }

    /// <summary>
    /// Рассчитать доступное количество
    /// </summary>
    public int CalculateAvailable(int onHand, int reserved)
    {
        return onHand - reserved;
    }

    /// <summary>
    /// Рассчитать статус запаса
    /// </summary>
    public StockStatus CalculateStatus(int available, int minStock)
    {
        if (available < 0) return StockStatus.NEGATIVE;
        if (available == 0) return StockStatus.CRITICAL;
        if (available < minStock) return StockStatus.LOW;
        return StockStatus.OK;
    }

    /// <summary>
    /// Обновить остаток (OnHand)
    /// </summary>
    public async Task UpdateOnHandAsync(int groupId, int newOnHand)
    {
        if (newOnHand < 0)
        {
            throw new InvalidOperationException("Остаток не может быть отрицательным");
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            // Создать если не существует
            inventory = new Inventory
            {
                GroupId = groupId,
                OnHand = newOnHand,
                Reserved = 0
            };
            _context.Inventories.Add(inventory);
        }
        else
        {
            inventory.OnHand = newOnHand;
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Зарезервировать товар
    /// </summary>
    public async Task ReserveAsync(int groupId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            throw new InvalidOperationException($"Остатки для товара {groupId} не найдены");
        }

        var available = inventory.OnHand - inventory.Reserved;
        if (available < quantity)
        {
            throw new InvalidOperationException(
                $"Недостаточно доступного товара. Доступно: {available}, запрошено: {quantity}");
        }

        inventory.Reserved += quantity;
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Снять резерв
    /// </summary>
    public async Task ReleaseReserveAsync(int groupId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            throw new InvalidOperationException($"Остатки для товара {groupId} не найдены");
        }

        if (inventory.Reserved < quantity)
        {
            throw new InvalidOperationException(
                $"Зарезервировано меньше, чем запрошено к снятию. Зарезервировано: {inventory.Reserved}, запрошено: {quantity}");
        }

        inventory.Reserved -= quantity;
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Получить товары с низким остатком
    /// </summary>
    public async Task<List<(ProductGroup Product, Inventory Inventory)>> GetLowStockProductsAsync()
    {
        var results = await _context.ProductGroups
            .Include(p => p.Inventory)
            .Where(p => !p.IsArchived)
            .ToListAsync();

        return results
            .Where(p => p.Inventory != null && 
                       (p.Inventory.OnHand - p.Inventory.Reserved) < p.MinStock &&
                       (p.Inventory.OnHand - p.Inventory.Reserved) > 0)
            .Select(p => (p, p.Inventory!))
            .ToList();
    }

    /// <summary>
    /// Получить товары с критическим остатком (0)
    /// </summary>
    public async Task<List<(ProductGroup Product, Inventory Inventory)>> GetCriticalStockProductsAsync()
    {
        var results = await _context.ProductGroups
            .Include(p => p.Inventory)
            .Where(p => !p.IsArchived)
            .ToListAsync();

        return results
            .Where(p => p.Inventory != null && 
                       (p.Inventory.OnHand - p.Inventory.Reserved) == 0)
            .Select(p => (p, p.Inventory!))
            .ToList();
    }

    /// <summary>
    /// Получить товары с отрицательным остатком (ошибка учёта)
    /// </summary>
    public async Task<List<(ProductGroup Product, Inventory Inventory)>> GetNegativeStockProductsAsync()
    {
        var results = await _context.ProductGroups
            .Include(p => p.Inventory)
            .Where(p => !p.IsArchived)
            .ToListAsync();

        return results
            .Where(p => p.Inventory != null && 
                       (p.Inventory.OnHand - p.Inventory.Reserved) < 0)
            .Select(p => (p, p.Inventory!))
            .ToList();
    }
}

