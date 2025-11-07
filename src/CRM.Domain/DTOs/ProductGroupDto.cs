using CRM.Domain.Enums;

namespace CRM.Domain.DTOs;

/// <summary>
/// DTO для товарной группы с данными остатков и статусом
/// </summary>
public class ProductGroupDto
{
    public int Id { get; set; }
    public ProductType Type { get; set; }
    public string UnifiedName { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Sku { get; set; }
    public string Unit { get; set; } = "шт";
    public int MinStock { get; set; }
    public bool IsArchived { get; set; }
    public string? Notes { get; set; }
    
    // Данные остатков
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public int Available { get; set; }
    
    // Статус запаса
    public StockStatus Status { get; set; }
    
    // Количество синонимов
    public int AliasCount { get; set; }
    
    // Список синонимов
    public List<ProductAliasDto> Aliases { get; set; } = new();
    
    // Количество комплектующих в BOM (для радио)
    public int BomItemsCount { get; set; }

    // Детальный список BOM
    public List<BomLinkDto> BomLinks { get; set; } = new();
}
