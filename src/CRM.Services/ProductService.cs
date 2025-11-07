using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.Enums;
using CRM.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CRM.Services;

/// <summary>
/// Сервис для работы с товарами
/// </summary>
public class ProductService
{
    private readonly WarehouseDbContext _context;

    public ProductService(WarehouseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получить все товары определенного типа
    /// </summary>
    public async Task<List<ProductGroupDto>> GetProductsByTypeAsync(ProductType type, bool includeArchived = false)
    {
        var query = _context.ProductGroups
            .Include(p => p.Inventory)
            .Include(p => p.Aliases)
            .Where(p => p.Type == type);

        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var products = await query.ToListAsync();

        return products.Select(p => MapToDto(p)).ToList();
    }

    /// <summary>
    /// Получить товар по ID
    /// </summary>
    public async Task<ProductGroupDto?> GetProductByIdAsync(int id)
    {
        var product = await _context.ProductGroups
            .Include(p => p.Inventory)
            .Include(p => p.Aliases)
            .Include(p => p.BomLinks)
                .ThenInclude(b => b.Accessory)
                    .ThenInclude(a => a.Inventory)
            .FirstOrDefaultAsync(p => p.Id == id);

        return product != null ? MapToDto(product) : null;
    }

    /// <summary>
    /// Создать новый товар
    /// </summary>
    public async Task<ProductGroup> CreateProductAsync(ProductGroup product)
    {
        // Проверка уникальности названия
        var exists = await _context.ProductGroups
            .AnyAsync(p => p.UnifiedName == product.UnifiedName);

        if (exists)
        {
            throw new InvalidOperationException($"Товар с названием '{product.UnifiedName}' уже существует");
        }

        // Проверка уникальности SKU
        if (!string.IsNullOrWhiteSpace(product.Sku))
        {
            var skuExists = await _context.ProductGroups
                .AnyAsync(p => p.Sku == product.Sku);

            if (skuExists)
            {
                throw new InvalidOperationException($"Товар с SKU '{product.Sku}' уже существует");
            }
        }

        product.CreatedAt = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        _context.ProductGroups.Add(product);
        await _context.SaveChangesAsync();

        // Создать запись в Inventory после получения ID
        var inventory = new Inventory
        {
            GroupId = product.Id,
            OnHand = 0,
            Reserved = 0
        };
        _context.Inventories.Add(inventory);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return product;
    }

    /// <summary>
    /// Обновить товар
    /// </summary>
    public async Task UpdateProductAsync(ProductGroup product)
    {
        // Проверка уникальности названия
        var exists = await _context.ProductGroups
            .AnyAsync(p => p.UnifiedName == product.UnifiedName && p.Id != product.Id);

        if (exists)
        {
            throw new InvalidOperationException($"Товар с названием '{product.UnifiedName}' уже существует");
        }

        // Проверка уникальности SKU
        if (!string.IsNullOrWhiteSpace(product.Sku))
        {
            var skuExists = await _context.ProductGroups
                .AnyAsync(p => p.Sku == product.Sku && p.Id != product.Id);

            if (skuExists)
            {
                throw new InvalidOperationException($"Товар с SKU '{product.Sku}' уже существует");
            }
        }

        product.UpdatedAt = DateTime.UtcNow;
        _context.ProductGroups.Update(product);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Архивировать товар
    /// </summary>
    public async Task ArchiveProductAsync(int id)
    {
        var product = await _context.ProductGroups.FindAsync(id);
        if (product != null)
        {
            product.IsArchived = true;
            product.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Восстановить товар из архива
    /// </summary>
    public async Task UnarchiveProductAsync(int id)
    {
        var product = await _context.ProductGroups.FindAsync(id);
        if (product != null)
        {
            product.IsArchived = false;
            product.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Маппинг в DTO
    /// </summary>
    private ProductGroupDto MapToDto(ProductGroup product)
    {
        var inventory = product.Inventory ?? new Inventory();
        var available = inventory.OnHand - inventory.Reserved;
        
        return new ProductGroupDto
        {
            Id = product.Id,
            Type = product.Type,
            UnifiedName = product.UnifiedName,
            Brand = product.Brand,
            Model = product.Model,
            Sku = product.Sku,
            Unit = product.Unit,
            MinStock = product.MinStock,
            IsArchived = product.IsArchived,
            Notes = product.Notes,
            OnHand = inventory.OnHand,
            Reserved = inventory.Reserved,
            Available = available,
            Status = CalculateStatus(available, product.MinStock),
            AliasCount = product.Aliases?.Count ?? 0,
            Aliases = product.Aliases?.Select(a => new ProductAliasDto
            {
                Id = a.Id,
                GroupId = a.GroupId,
                Alias = a.Alias,
                IsPrimary = a.IsPrimary
            }).ToList() ?? new List<ProductAliasDto>(),
            BomItemsCount = product.BomLinks?.Count ?? 0,
            BomLinks = MapBomLinks(product.BomLinks)
        };
    }

    /// <summary>
    /// Рассчитать статус запаса
    /// </summary>
    private StockStatus CalculateStatus(int available, int minStock)
    {
        if (available < 0) return StockStatus.NEGATIVE;
        if (available == 0) return StockStatus.CRITICAL;
        if (available < minStock) return StockStatus.LOW;
        return StockStatus.OK;
    }

    private List<BomLinkDto> MapBomLinks(ICollection<BomLink>? bomLinks)
    {
        if (bomLinks == null || bomLinks.Count == 0)
        {
            return new List<BomLinkDto>();
        }

        var result = new List<BomLinkDto>(bomLinks.Count);
        foreach (var link in bomLinks)
        {
            var accessory = link.Accessory;
            var accessoryInventory = accessory?.Inventory;

            result.Add(new BomLinkDto
            {
                Id = link.Id,
                RadioGroupId = link.RadioGroupId,
                AccessoryGroupId = link.AccessoryGroupId,
                AccessoryName = accessory?.UnifiedName ?? string.Empty,
                AccessoryBrand = accessory?.Brand,
                AccessoryModel = accessory?.Model,
                QuantityPerKit = link.QuantityPerKit,
                Required = link.Required,
                AccessoryOnHand = accessoryInventory?.OnHand ?? 0,
                AccessoryAvailable = accessoryInventory != null
                    ? accessoryInventory.OnHand - accessoryInventory.Reserved
                    : 0
            });
        }

        return result;
    }
}
