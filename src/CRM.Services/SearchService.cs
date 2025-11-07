using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.DTOs;
using CRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace CRM.Services;

/// <summary>
/// Сервис поиска товаров
/// </summary>
public class SearchService
{
    private readonly WarehouseDbContext _context;
    private readonly AliasService _aliasService;

    public SearchService(WarehouseDbContext context, AliasService aliasService)
    {
        _context = context;
        _aliasService = aliasService;
    }

    /// <summary>
    /// Универсальный поиск товаров
    /// </summary>
    public async Task<List<ProductGroupDto>> SearchProductsAsync(
        string? searchQuery = null,
        ProductType? type = null,
        StockStatus? status = null,
        bool includeArchived = false)
    {
        IQueryable<ProductGroup> query = _context.ProductGroups
            .Include(p => p.Inventory)
            .Include(p => p.Aliases)
            .Include(p => p.BomLinks)
                .ThenInclude(b => b.Accessory)
                    .ThenInclude(a => a.Inventory);

        // Фильтр по типу
        if (type.HasValue)
        {
            query = query.Where(p => p.Type == type.Value);
        }

        // Фильтр по архиву
        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var products = await query.ToListAsync();

        // Фильтр по статусу (после загрузки, т.к. Available вычисляется)
        if (status.HasValue)
        {
            products = products.Where(p =>
            {
                if (p.Inventory == null) return false;
                var available = p.Inventory.OnHand - p.Inventory.Reserved;
                var currentStatus = CalculateStatus(available, p.MinStock);
                return currentStatus == status.Value;
            }).ToList();
        }

        // Поиск по запросу
        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            products = await FilterBySearchQuery(products, searchQuery);
        }

        return products.Select(p => MapToDto(p)).ToList();
    }

    /// <summary>
    /// Фильтрация по поисковому запросу
    /// </summary>
    private async Task<List<ProductGroup>> FilterBySearchQuery(List<ProductGroup> products, string searchQuery)
    {
        var results = new List<ProductGroup>();

        // 1. Точное совпадение по normalized_alias
        var normalized = _aliasService.Normalize(searchQuery);
        var exactMatch = await _context.ProductAliases
            .Include(a => a.ProductGroup)
            .ThenInclude(p => p.Inventory)
            .Include(a => a.ProductGroup)
            .ThenInclude(p => p.Aliases)
            .Include(a => a.ProductGroup)
            .ThenInclude(p => p.BomLinks)
            .FirstOrDefaultAsync(a => a.NormalizedAlias == normalized);

        if (exactMatch != null && products.Any(p => p.Id == exactMatch.GroupId))
        {
            var product = products.First(p => p.Id == exactMatch.GroupId);
            if (!results.Contains(product))
            {
                results.Add(product);
            }
        }

        // 2. FTS5 поиск по alias
        var ftsResults = await SearchAliasesFTS(searchQuery);
        foreach (var aliasId in ftsResults)
        {
            var alias = await _context.ProductAliases
                .Include(a => a.ProductGroup)
                .FirstOrDefaultAsync(a => a.Id == aliasId);

            if (alias != null && products.Any(p => p.Id == alias.GroupId))
            {
                var product = products.First(p => p.Id == alias.GroupId);
                if (!results.Contains(product))
                {
                    results.Add(product);
                }
            }
        }

        // 3. Поиск по полям ProductGroup
        var lowerQuery = searchQuery.ToLowerInvariant();
        var fieldMatches = products.Where(p =>
            (p.UnifiedName?.ToLowerInvariant().Contains(lowerQuery) ?? false) ||
            (p.Brand?.ToLowerInvariant().Contains(lowerQuery) ?? false) ||
            (p.Model?.ToLowerInvariant().Contains(lowerQuery) ?? false) ||
            (p.Sku?.ToLowerInvariant().Contains(lowerQuery) ?? false)
        ).ToList();

        foreach (var product in fieldMatches)
        {
            if (!results.Contains(product))
            {
                results.Add(product);
            }
        }

        return results;
    }

    /// <summary>
    /// FTS5 поиск по синонимам
    /// </summary>
    private async Task<List<int>> SearchAliasesFTS(string query)
    {
        var results = new List<int>();

        try
        {
            var connection = _context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
                await connection.OpenAsync();

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT rowid 
                    FROM fts_aliases 
                    WHERE fts_aliases MATCH @query
                    LIMIT 50
                ";
                command.Parameters.Add(new SqliteParameter("@query", query));

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    results.Add(reader.GetInt32(0));
                }
            }
            finally
            {
                if (!wasOpen && connection.State == System.Data.ConnectionState.Open)
                    connection.Close();
            }
        }
        catch
        {
            // FTS5 может не быть настроен, возвращаем пустой список
        }

        return results;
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

        return bomLinks.Select(link =>
        {
            var accessory = link.Accessory;
            var inventory = accessory?.Inventory;

            return new BomLinkDto
            {
                Id = link.Id,
                RadioGroupId = link.RadioGroupId,
                AccessoryGroupId = link.AccessoryGroupId,
                AccessoryName = accessory?.UnifiedName ?? string.Empty,
                AccessoryBrand = accessory?.Brand,
                AccessoryModel = accessory?.Model,
                QuantityPerKit = link.QuantityPerKit,
                Required = link.Required,
                AccessoryOnHand = inventory?.OnHand ?? 0,
                AccessoryAvailable = inventory != null ? inventory.OnHand - inventory.Reserved : 0
            };
        }).ToList();
    }
}
