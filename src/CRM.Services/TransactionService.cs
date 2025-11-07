using CRM.Data;
using CRM.Domain.Models;
using CRM.Domain.Enums;
using CRM.Domain.DTOs;
using Microsoft.EntityFrameworkCore;
using CRM.Domain.Interfaces;

namespace CRM.Services;

/// <summary>
/// Сервис для работы с транзакциями движения товаров
/// </summary>
public class TransactionService
{
    private readonly WarehouseDbContext _context;
    private readonly InventoryService _inventoryService;
    private readonly IAppSettings _appSettings;
    private UndoEntry? _lastUndoEntry;
    private bool _undoSuppressed;

    public TransactionService(WarehouseDbContext context, InventoryService inventoryService, IAppSettings appSettings)
    {
        _context = context;
        _inventoryService = inventoryService;
        _appSettings = appSettings;
    }

    /// <summary>
    /// Приход товара (IN)
    /// </summary>
    public async Task<StockTransaction> IncomingAsync(int groupId, int quantity, string? reference = null, string? comment = null)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            inventory = new Inventory { GroupId = groupId, OnHand = 0, Reserved = 0 };
            _context.Inventories.Add(inventory);
        }

        var previousOnHand = inventory.OnHand;
        inventory.OnHand += quantity;

        var transaction = new StockTransaction
        {
            GroupId = groupId,
            Kind = TransactionKind.IN,
            QtyChange = quantity,
            Reference = reference,
            Comment = comment,
            CreatedAt = DateTime.UtcNow
        };

        _context.StockTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        RegisterUndo(new UndoEntry(TransactionKind.IN, groupId, quantity, previousOnHand, inventory.Reserved));

        return transaction;
    }

    /// <summary>
    /// Отгрузка/Списание товара (OUT)
    /// </summary>
    public async Task<StockTransaction> OutgoingAsync(int groupId, int quantity, string? reference = null, string? comment = null)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            throw new InvalidOperationException($"Остатки для товара {groupId} не найдены");
        }

        var available = inventory.OnHand - inventory.Reserved;
        if (available < quantity)
        {
            throw new InvalidOperationException(
                $"Недостаточно доступного товара. Доступно: {available}, запрошено: {quantity}");
        }

        var previousOnHand = inventory.OnHand;
        inventory.OnHand -= quantity;

        var transaction = new StockTransaction
        {
            GroupId = groupId,
            Kind = TransactionKind.OUT,
            QtyChange = -quantity,
            Reference = reference,
            Comment = comment,
            CreatedAt = DateTime.UtcNow
        };

        _context.StockTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        RegisterUndo(new UndoEntry(TransactionKind.OUT, groupId, quantity, previousOnHand, inventory.Reserved));

        return transaction;
    }

    /// <summary>
    /// Корректировка остатка (ADJUST)
    /// </summary>
    public async Task<StockTransaction> AdjustAsync(int groupId, int targetQuantity, string? comment = null)
    {
        if (targetQuantity < 0)
        {
            throw new ArgumentException("Целевое количество не может быть отрицательным", nameof(targetQuantity));
        }

        var inventory = await _context.Inventories.FindAsync(groupId);
        if (inventory == null)
        {
            inventory = new Inventory { GroupId = groupId, OnHand = 0, Reserved = 0 };
            _context.Inventories.Add(inventory);
        }

        var previousOnHand = inventory.OnHand;
        var difference = targetQuantity - inventory.OnHand;
        inventory.OnHand = targetQuantity;

        var transaction = new StockTransaction
        {
            GroupId = groupId,
            Kind = TransactionKind.ADJUST,
            QtyChange = difference,
            Reference = null,
            Comment = comment ?? $"Корректировка: {inventory.OnHand - difference} → {targetQuantity}",
            CreatedAt = DateTime.UtcNow
        };

        _context.StockTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        RegisterUndo(new UndoEntry(TransactionKind.ADJUST, groupId, difference, previousOnHand, inventory.Reserved));

        return transaction;
    }

    /// <summary>
    /// Резервирование товара (RESERVE)
    /// </summary>
    public async Task<StockTransaction> ReserveAsync(int groupId, int quantity, string? reference = null, string? comment = null)
    {
        EnsureReservationEnabled();

        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        await _inventoryService.ReserveAsync(groupId, quantity);

        var transaction = new StockTransaction
        {
            GroupId = groupId,
            Kind = TransactionKind.RESERVE,
            QtyChange = -quantity, // Уменьшение доступного
            Reference = reference,
            Comment = comment,
            CreatedAt = DateTime.UtcNow
        };

        _context.StockTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        RegisterUndo(new UndoEntry(TransactionKind.RESERVE, groupId, quantity, null, null));

        return transaction;
    }

    /// <summary>
    /// Снятие резерва (RELEASE)
    /// </summary>
    public async Task<StockTransaction> ReleaseReserveAsync(int groupId, int quantity, string? reference = null, string? comment = null)
    {
        EnsureReservationEnabled();

        if (quantity <= 0)
        {
            throw new ArgumentException("Количество должно быть больше 0", nameof(quantity));
        }

        await _inventoryService.ReleaseReserveAsync(groupId, quantity);

        var transaction = new StockTransaction
        {
            GroupId = groupId,
            Kind = TransactionKind.RELEASE,
            QtyChange = quantity, // Увеличение доступного
            Reference = reference,
            Comment = comment,
            CreatedAt = DateTime.UtcNow
        };

        _context.StockTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        RegisterUndo(new UndoEntry(TransactionKind.RELEASE, groupId, quantity, null, null));

        return transaction;
    }

    /// <summary>
    /// Получить историю транзакций по товару
    /// </summary>
    public async Task<List<StockTransactionDto>> GetTransactionHistoryAsync(
        int? groupId = null,
        TransactionKind? kind = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 100)
    {
        var query = _context.StockTransactions
            .Include(t => t.ProductGroup)
            .AsQueryable();

        if (groupId.HasValue)
        {
            query = query.Where(t => t.GroupId == groupId.Value);
        }

        if (kind.HasValue)
        {
            query = query.Where(t => t.Kind == kind.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(t => t.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(t => t.CreatedAt <= toDate.Value);
        }

        var transactions = await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(limit)
            .ToListAsync();

        return transactions.Select(t => new StockTransactionDto
        {
            Id = t.Id,
            GroupId = t.GroupId,
            ProductName = t.ProductGroup.UnifiedName,
            Kind = t.Kind,
            QtyChange = t.QtyChange,
            Reference = t.Reference,
            Comment = t.Comment,
            CreatedAt = t.CreatedAt
        }).ToList();
    }

    private void EnsureReservationEnabled()
    {
        if (!_appSettings.ReservationEnabled)
        {
            throw new InvalidOperationException("Операции резервирования отключены в настройках.");
        }
    }

    /// <summary>
    /// Возможен ли откат последней операции
    /// </summary>
    public bool CanUndoLastOperation() => _lastUndoEntry != null;

    /// <summary>
    /// Отменить последнюю операцию склада
    /// </summary>
    public async Task<bool> UndoLastOperationAsync(string? comment = null)
    {
        if (_lastUndoEntry == null)
        {
            return false;
        }

        var entry = _lastUndoEntry;
        _lastUndoEntry = null;

        try
        {
            _undoSuppressed = true;

            var undoComment = $"UNDO {entry.Kind}" + (string.IsNullOrWhiteSpace(comment) ? string.Empty : $" ({comment})");

            switch (entry.Kind)
            {
                case TransactionKind.IN:
                    await OutgoingAsync(entry.GroupId, entry.Quantity, null, undoComment);
                    break;
                case TransactionKind.OUT:
                    await IncomingAsync(entry.GroupId, entry.Quantity, null, undoComment);
                    break;
                case TransactionKind.ADJUST:
                    var previous = entry.PreviousOnHand ?? 0;
                    await AdjustAsync(entry.GroupId, previous, undoComment);
                    break;
                case TransactionKind.RESERVE:
                    await ReleaseReserveAsync(entry.GroupId, entry.Quantity, null, undoComment);
                    break;
                case TransactionKind.RELEASE:
                    await ReserveAsync(entry.GroupId, entry.Quantity, null, undoComment);
                    break;
                default:
                    return false;
            }

            return true;
        }
        finally
        {
            _undoSuppressed = false;
            _lastUndoEntry = null;
        }
    }

    private void RegisterUndo(UndoEntry entry)
    {
        if (_undoSuppressed)
        {
            return;
        }
        _lastUndoEntry = entry;
    }

    private record UndoEntry(TransactionKind Kind, int GroupId, int Quantity, int? PreviousOnHand, int? PreviousReserved);
}
