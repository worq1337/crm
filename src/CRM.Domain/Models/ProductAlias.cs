namespace CRM.Domain.Models;

/// <summary>
/// Синоним/вариант/код для товарной группы
/// </summary>
public class ProductAlias
{
    /// <summary>
    /// ID
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// ID товарной группы
    /// </summary>
    public int GroupId { get; set; }
    
    /// <summary>
    /// Синоним/альтернативное название
    /// </summary>
    public string Alias { get; set; } = string.Empty;
    
    /// <summary>
    /// Нормализованная версия синонима (для быстрого поиска)
    /// </summary>
    public string NormalizedAlias { get; set; } = string.Empty;
    
    /// <summary>
    /// Является ли первичным синонимом
    /// </summary>
    public bool IsPrimary { get; set; } = false;
    
    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Навигационные свойства
    
    /// <summary>
    /// Товарная группа
    /// </summary>
    public ProductGroup ProductGroup { get; set; } = null!;
}

