using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CRM.Services;

/// <summary>
/// Сервис для работы с синонимами товаров
/// </summary>
public class AliasService
{
    private readonly WarehouseDbContext _context;

    public AliasService(WarehouseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Нормализация строки для поиска
    /// </summary>
    public string Normalize(string input)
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
            // Допускаем плюс, если важно для модели
            // if (ch == '+') sb.Append(ch);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Добавить синоним к товару
    /// </summary>
    public async Task<ProductAlias> AddAliasAsync(int groupId, string alias, bool isPrimary = false)
    {
        var normalizedAlias = Normalize(alias);

        // Проверка уникальности
        var existing = await _context.ProductAliases
            .FirstOrDefaultAsync(a => a.NormalizedAlias == normalizedAlias);

        if (existing != null)
        {
            throw new InvalidOperationException($"Синоним '{alias}' уже используется для другого товара");
        }

        var productAlias = new ProductAlias
        {
            GroupId = groupId,
            Alias = alias,
            NormalizedAlias = normalizedAlias,
            IsPrimary = isPrimary
        };

        _context.ProductAliases.Add(productAlias);
        await _context.SaveChangesAsync();

        return productAlias;
    }

    /// <summary>
    /// Удалить синоним
    /// </summary>
    public async Task DeleteAliasAsync(int aliasId)
    {
        var alias = await _context.ProductAliases.FindAsync(aliasId);
        if (alias != null)
        {
            _context.ProductAliases.Remove(alias);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Получить все синонимы товара
    /// </summary>
    public async Task<List<ProductAliasDto>> GetAliasesByGroupIdAsync(int groupId)
    {
        return await _context.ProductAliases
            .Where(a => a.GroupId == groupId)
            .Select(a => new ProductAliasDto
            {
                Id = a.Id,
                GroupId = a.GroupId,
                Alias = a.Alias,
                IsPrimary = a.IsPrimary
            })
            .ToListAsync();
    }

    /// <summary>
    /// Установить синоним как первичный
    /// </summary>
    public async Task SetPrimaryAliasAsync(int aliasId)
    {
        var alias = await _context.ProductAliases.FindAsync(aliasId);
        if (alias == null) return;

        // Сбросить первичный флаг у других синонимов этой группы
        var otherAliases = await _context.ProductAliases
            .Where(a => a.GroupId == alias.GroupId && a.Id != aliasId)
            .ToListAsync();

        foreach (var other in otherAliases)
        {
            other.IsPrimary = false;
        }

        alias.IsPrimary = true;
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Найти товар по синониму
    /// </summary>
    public async Task<ProductGroup?> FindProductByAliasAsync(string alias)
    {
        var normalized = Normalize(alias);
        
        var productAlias = await _context.ProductAliases
            .Include(a => a.ProductGroup)
            .FirstOrDefaultAsync(a => a.NormalizedAlias == normalized);

        return productAlias?.ProductGroup;
    }
}

