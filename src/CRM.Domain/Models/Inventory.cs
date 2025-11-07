namespace CRM.Domain.Models;

/// <summary>
/// Остатки товара
/// </summary>
public class Inventory
{
    /// <summary>
    /// ID товарной группы (первичный ключ)
    /// </summary>
    public int GroupId { get; set; }
    
    /// <summary>
    /// Физический остаток на складе
    /// </summary>
    public int OnHand { get; set; } = 0;
    
    /// <summary>
    /// Зарезервированное количество
    /// </summary>
    public int Reserved { get; set; } = 0;
    
    /// <summary>
    /// Доступное количество (OnHand - Reserved)
    /// Вычисляется динамически
    /// </summary>
    public int Available => OnHand - Reserved;
    
    // Навигационные свойства
    
    /// <summary>
    /// Товарная группа
    /// </summary>
    public ProductGroup ProductGroup { get; set; } = null!;
}

