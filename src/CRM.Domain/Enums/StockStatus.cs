namespace CRM.Domain.Enums;

/// <summary>
/// Статус запаса товара
/// </summary>
public enum StockStatus
{
    /// <summary>
    /// Всё в порядке (Available >= MinStock)
    /// </summary>
    OK,
    
    /// <summary>
    /// Низкий остаток (0 < Available < MinStock)
    /// </summary>
    LOW,
    
    /// <summary>
    /// Критический остаток (Available = 0)
    /// </summary>
    CRITICAL,
    
    /// <summary>
    /// Отрицательный остаток - ошибка учёта (Available < 0)
    /// </summary>
    NEGATIVE
}

