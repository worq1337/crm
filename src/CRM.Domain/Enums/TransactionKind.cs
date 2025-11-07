namespace CRM.Domain.Enums;

/// <summary>
/// Тип операции движения товара
/// </summary>
public enum TransactionKind
{
    /// <summary>
    /// Приход
    /// </summary>
    IN,
    
    /// <summary>
    /// Отгрузка/Списание
    /// </summary>
    OUT,
    
    /// <summary>
    /// Корректировка
    /// </summary>
    ADJUST,
    
    /// <summary>
    /// Резервирование
    /// </summary>
    RESERVE,
    
    /// <summary>
    /// Снятие резерва
    /// </summary>
    RELEASE
}

