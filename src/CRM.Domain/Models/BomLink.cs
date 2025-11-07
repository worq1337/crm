namespace CRM.Domain.Models;

/// <summary>
/// Связь комплектующих с рацией (Bill of Materials)
/// </summary>
public class BomLink
{
    /// <summary>
    /// ID
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// ID рации
    /// </summary>
    public int RadioGroupId { get; set; }
    
    /// <summary>
    /// ID комплектующего
    /// </summary>
    public int AccessoryGroupId { get; set; }
    
    /// <summary>
    /// Количество комплектующих на 1 единицу рации
    /// </summary>
    public int QuantityPerKit { get; set; } = 1;
    
    /// <summary>
    /// Обязательное ли комплектующее
    /// </summary>
    public bool Required { get; set; } = true;
    
    // Навигационные свойства
    
    /// <summary>
    /// Рация
    /// </summary>
    public ProductGroup Radio { get; set; } = null!;
    
    /// <summary>
    /// Комплектующее
    /// </summary>
    public ProductGroup Accessory { get; set; } = null!;
}

