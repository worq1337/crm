using CRM.Domain.Enums;

namespace CRM.Domain.Models;

/// <summary>
/// Товарная группа (единое наименование, мастер-товар)
/// </summary>
public class ProductGroup
{
    /// <summary>
    /// ID
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// Тип товара (Рация или Комплектующее)
    /// </summary>
    public ProductType Type { get; set; }
    
    /// <summary>
    /// Единое наименование (обязательное, уникальное)
    /// </summary>
    public string UnifiedName { get; set; } = string.Empty;
    
    /// <summary>
    /// Бренд
    /// </summary>
    public string? Brand { get; set; }
    
    /// <summary>
    /// Модель
    /// </summary>
    public string? Model { get; set; }
    
    /// <summary>
    /// SKU/Артикул (уникальный, если задан)
    /// </summary>
    public string? Sku { get; set; }
    
    /// <summary>
    /// Единица измерения (по умолчанию "шт")
    /// </summary>
    public string Unit { get; set; } = "шт";
    
    /// <summary>
    /// Минимальный остаток для индикаторов
    /// </summary>
    public int MinStock { get; set; } = 0;
    
    /// <summary>
    /// Флаг архивации (скрывает с дэшборда, но сохраняет историю)
    /// </summary>
    public bool IsArchived { get; set; } = false;
    
    /// <summary>
    /// Примечания/описание
    /// </summary>
    public string? Notes { get; set; }
    
    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Дата последнего обновления
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
    
    // Навигационные свойства
    
    /// <summary>
    /// Синонимы/альтернативные названия
    /// </summary>
    public ICollection<ProductAlias> Aliases { get; set; } = new List<ProductAlias>();
    
    /// <summary>
    /// Остатки
    /// </summary>
    public Inventory? Inventory { get; set; }
    
    /// <summary>
    /// История транзакций
    /// </summary>
    public ICollection<StockTransaction> Transactions { get; set; } = new List<StockTransaction>();
    
    /// <summary>
    /// Привязки комплектующих (если это Рация)
    /// </summary>
    public ICollection<BomLink> BomLinks { get; set; } = new List<BomLink>();
}

