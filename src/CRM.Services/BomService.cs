using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.Enums;
using CRM.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CRM.Services;

/// <summary>
/// Сервис для работы с BOM (Bill of Materials) - привязкой комплектующих к рациям
/// </summary>
public class BomService
{
    private readonly WarehouseDbContext _context;

    public BomService(WarehouseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Добавить комплектующее к рации
    /// </summary>
    public async Task<BomLink> AddBomLinkAsync(int radioGroupId, int accessoryGroupId, int quantityPerKit, bool required = true)
    {
        // Проверка что радио действительно Radio
        var radio = await _context.ProductGroups.FindAsync(radioGroupId);
        if (radio == null || radio.Type != ProductType.Radio)
        {
            throw new InvalidOperationException("Товар должен быть типа Radio");
        }

        // Проверка что комплектующее действительно Accessory
        var accessory = await _context.ProductGroups.FindAsync(accessoryGroupId);
        if (accessory == null || accessory.Type != ProductType.Accessory)
        {
            throw new InvalidOperationException("Товар должен быть типа Accessory");
        }

        if (quantityPerKit < 1)
        {
            throw new ArgumentException("Количество должно быть >= 1", nameof(quantityPerKit));
        }

        // Проверка уникальности пары
        var exists = await _context.BomLinks
            .AnyAsync(b => b.RadioGroupId == radioGroupId && b.AccessoryGroupId == accessoryGroupId);

        if (exists)
        {
            throw new InvalidOperationException("Такая связь уже существует");
        }

        var bomLink = new BomLink
        {
            RadioGroupId = radioGroupId,
            AccessoryGroupId = accessoryGroupId,
            QuantityPerKit = quantityPerKit,
            Required = required
        };

        _context.BomLinks.Add(bomLink);
        await _context.SaveChangesAsync();

        return bomLink;
    }

    /// <summary>
    /// Удалить комплектующее из состава рации
    /// </summary>
    public async Task RemoveBomLinkAsync(int bomLinkId)
    {
        var bomLink = await _context.BomLinks.FindAsync(bomLinkId);
        if (bomLink != null)
        {
            _context.BomLinks.Remove(bomLink);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Обновить BOM связь
    /// </summary>
    public async Task UpdateBomLinkAsync(int bomLinkId, int quantityPerKit, bool required)
    {
        if (quantityPerKit < 1)
        {
            throw new ArgumentException("Количество должно быть >= 1", nameof(quantityPerKit));
        }

        var bomLink = await _context.BomLinks.FindAsync(bomLinkId);
        if (bomLink == null)
        {
            throw new InvalidOperationException("BOM связь не найдена");
        }

        bomLink.QuantityPerKit = quantityPerKit;
        bomLink.Required = required;

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Получить все комплектующие для рации
    /// </summary>
    public async Task<List<BomLinkDto>> GetBomLinksForRadioAsync(int radioGroupId)
    {
        var links = await _context.BomLinks
            .Include(b => b.Accessory)
            .ThenInclude(a => a.Inventory)
            .Where(b => b.RadioGroupId == radioGroupId)
            .ToListAsync();

        return links.Select(b => new BomLinkDto
        {
            Id = b.Id,
            RadioGroupId = b.RadioGroupId,
            AccessoryGroupId = b.AccessoryGroupId,
            AccessoryName = b.Accessory.UnifiedName,
            AccessoryBrand = b.Accessory.Brand,
            AccessoryModel = b.Accessory.Model,
            QuantityPerKit = b.QuantityPerKit,
            Required = b.Required,
            AccessoryOnHand = b.Accessory.Inventory?.OnHand ?? 0,
            AccessoryAvailable = (b.Accessory.Inventory?.OnHand ?? 0) - (b.Accessory.Inventory?.Reserved ?? 0)
        }).ToList();
    }

    /// <summary>
    /// Скопировать набор комплектующих из одной рации в другую
    /// </summary>
    public async Task CopyBomFromRadioAsync(int sourceRadioId, int targetRadioId)
    {
        // Проверка что оба товара - Radio
        var source = await _context.ProductGroups.FindAsync(sourceRadioId);
        var target = await _context.ProductGroups.FindAsync(targetRadioId);

        if (source == null || source.Type != ProductType.Radio)
        {
            throw new InvalidOperationException("Источник должен быть типа Radio");
        }

        if (target == null || target.Type != ProductType.Radio)
        {
            throw new InvalidOperationException("Цель должна быть типа Radio");
        }

        // Получить исходные BOM связи
        var sourceBomLinks = await _context.BomLinks
            .Where(b => b.RadioGroupId == sourceRadioId)
            .ToListAsync();

        // Создать новые связи для целевой рации
        foreach (var sourceLink in sourceBomLinks)
        {
            // Проверить что такой связи еще нет
            var exists = await _context.BomLinks
                .AnyAsync(b => b.RadioGroupId == targetRadioId && b.AccessoryGroupId == sourceLink.AccessoryGroupId);

            if (!exists)
            {
                var newLink = new BomLink
                {
                    RadioGroupId = targetRadioId,
                    AccessoryGroupId = sourceLink.AccessoryGroupId,
                    QuantityPerKit = sourceLink.QuantityPerKit,
                    Required = sourceLink.Required
                };
                _context.BomLinks.Add(newLink);
            }
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Проверить доступность комплектующих для сборки N комплектов рации
    /// </summary>
    public async Task<Dictionary<string, int>> CheckAccessoryAvailabilityAsync(int radioGroupId, int kitsCount)
    {
        var bomLinks = await GetBomLinksForRadioAsync(radioGroupId);
        var shortages = new Dictionary<string, int>();

        foreach (var link in bomLinks)
        {
            var required = link.QuantityPerKit * kitsCount;
            var shortage = required - link.AccessoryAvailable;

            if (shortage > 0)
            {
                shortages[link.AccessoryName] = shortage;
            }
        }

        return shortages;
    }
}

