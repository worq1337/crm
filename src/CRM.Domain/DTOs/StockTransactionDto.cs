using CRM.Domain.Enums;

namespace CRM.Domain.DTOs;

/// <summary>
/// DTO для транзакции движения товара
/// </summary>
public class StockTransactionDto
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public TransactionKind Kind { get; set; }
    public int QtyChange { get; set; }
    public string? Reference { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

