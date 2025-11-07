using CRM.Domain.Enums;

namespace CRM.Domain.Models;

/// <summary>
/// Транзакция движения товара
/// </summary>
public class StockTransaction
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
    /// Тип операции
    /// </summary>
    public TransactionKind Kind { get; set; }
    
    /// <summary>
    /// Изменение количества (знак обязателен: + для IN, - для OUT)
    /// </summary>
    public int QtyChange { get; set; }
    
    /// <summary>
    /// Номер документа/накладной/заказа (необязательный)
    /// </summary>
    public string? Reference { get; set; }
    
    /// <summary>
    /// Комментарий
    /// </summary>
    public string? Comment { get; set; }
    
    /// <summary>
    /// Дата создания транзакции
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Навигационные свойства
    
    /// <summary>
    /// Товарная группа
    /// </summary>
    public ProductGroup ProductGroup { get; set; } = null!;
}

