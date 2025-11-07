using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CRM.Data;
using CRM.Domain.DTOs;
using CRM.Domain.Enums;
using CRM.Services;
using CRM.Infrastructure;

namespace CRM.App.Wpf.ViewModels;

public class DashboardViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly WarehouseDbContext _context;
    private readonly SearchService _searchService;
    private readonly ProductService _productService;
    private readonly TransactionService _transactionService;
    private readonly InventoryService _inventoryService;
    private readonly SettingsService _settingsService;
    private string _searchQuery = string.Empty;
    private ObservableCollection<ProductGroupDto> _products = new();
    private ProductGroupDto? _selectedProduct;
    private ProductGroupDto? _selectedProductDetails;
    private ProductType? _selectedCategoryFilter;
    private StockStatus? _selectedStatusFilter;
    private bool _showArchived;
    private bool _isBusy;

    public DashboardViewModel()
    {
        // Создать контекст (будет уничтожен при Dispose)
        _context = new WarehouseDbContext();
        var aliasService = new AliasService(_context);
        _searchService = new SearchService(_context, aliasService);
        _inventoryService = new InventoryService(_context);
        _settingsService = new SettingsService();
        _transactionService = new TransactionService(_context, _inventoryService, _settingsService);
        _productService = new ProductService(_context);
        
        ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
        RefreshCommand = new RelayCommand(_ => _ = LoadDataAsync());
        ApplyStatusFilterCommand = new RelayCommand(param => ApplyStatusFilter(param?.ToString()));
        OpenIncomingCommand = new RelayCommand(async _ => await ExecuteStockOperationAsync(TransactionKind.IN), _ => CanExecuteOperation());
        OpenOutgoingCommand = new RelayCommand(async _ => await ExecuteStockOperationAsync(TransactionKind.OUT), _ => CanExecuteOperation());
        OpenAdjustCommand = new RelayCommand(async _ => await ExecuteStockOperationAsync(TransactionKind.ADJUST), _ => CanExecuteOperation());
        OpenReserveCommand = new RelayCommand(async _ => await ExecuteStockOperationAsync(TransactionKind.RESERVE), _ => CanExecuteOperation());
        OpenReleaseCommand = new RelayCommand(async _ => await ExecuteStockOperationAsync(TransactionKind.RELEASE), _ => CanExecuteOperation());
        OpenHistoryCommand = new RelayCommand(_ => ShowHistory(), _ => CanExecuteOperation());
        UndoCommand = new RelayCommand(async _ => await UndoLastOperationAsync(), _ => _transactionService.CanUndoLastOperation());
        
        // Загрузить данные
        _ = LoadDataAsync();
    }

    public ObservableCollection<ProductGroupDto> Products
    {
        get => _products;
        set
        {
            _products = value;
            OnPropertyChanged();
            UpdateStatusCounts();
        }
    }

    public ProductGroupDto? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            _selectedProduct = value;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
            _ = LoadSelectedProductDetailsAsync();
        }
    }
    
    public ProductGroupDto? SelectedProductDetails
    {
        get => _selectedProductDetails;
        private set
        {
            _selectedProductDetails = value;
            OnPropertyChanged();
        }
    }
    
    public ProductType? SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        set
        {
            _selectedCategoryFilter = value;
            OnPropertyChanged();
            _ = SearchAsync();
        }
    }

    public StockStatus? SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            _selectedStatusFilter = value;
            OnPropertyChanged();
            _ = SearchAsync();
        }
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            _showArchived = value;
            OnPropertyChanged();
            _ = SearchAsync();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            _searchQuery = value;
            OnPropertyChanged();
            _ = SearchAsync();
        }
    }

    // Счётчики статусов
    private int _okCount;
    private int _lowCount;
    private int _criticalCount;
    private int _negativeCount;

    public int OkCount
    {
        get => _okCount;
        set { _okCount = value; OnPropertyChanged(); }
    }

    public int LowCount
    {
        get => _lowCount;
        set { _lowCount = value; OnPropertyChanged(); }
    }

    public int CriticalCount
    {
        get => _criticalCount;
        set { _criticalCount = value; OnPropertyChanged(); }
    }

    public int NegativeCount
    {
        get => _negativeCount;
        set { _negativeCount = value; OnPropertyChanged(); }
    }
    
    public ObservableCollection<ProductAliasDto> SelectedAliases { get; } = new();
    public ObservableCollection<BomLinkDto> SelectedBomLinks { get; } = new();
    public ObservableCollection<StockTransactionDto> RecentTransactions { get; } = new();

    public ICommand ClearFiltersCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ApplyStatusFilterCommand { get; }
    public ICommand OpenIncomingCommand { get; }
    public ICommand OpenOutgoingCommand { get; }
    public ICommand OpenAdjustCommand { get; }
    public ICommand OpenReserveCommand { get; }
    public ICommand OpenReleaseCommand { get; }
    public ICommand OpenHistoryCommand { get; }
    public ICommand UndoCommand { get; }

    private async Task LoadDataAsync()
    {
        try
        {
            IsBusy = true;
            var results = await _searchService.SearchProductsAsync();
            Products = new ObservableCollection<ProductGroupDto>(results);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки данных: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SearchAsync()
    {
        try
        {
            IsBusy = true;
            var results = await _searchService.SearchProductsAsync(
                SearchQuery,
                SelectedCategoryFilter,
                SelectedStatusFilter,
                ShowArchived);
            Products = new ObservableCollection<ProductGroupDto>(results);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка поиска: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    private void ClearFilters()
    {
        SearchQuery = string.Empty;
        SelectedCategoryFilter = null;
        SelectedStatusFilter = null;
        ShowArchived = false;
    }
    
    private void ApplyStatusFilter(string? statusName)
    {
        if (string.IsNullOrWhiteSpace(statusName))
        {
            SelectedStatusFilter = null;
            return;
        }

        if (Enum.TryParse<StockStatus>(statusName, out var status))
        {
            SelectedStatusFilter = SelectedStatusFilter == status ? null : status;
        }
    }

    private void UpdateStatusCounts()
    {
        OkCount = Products.Count(p => p.Status == StockStatus.OK);
        LowCount = Products.Count(p => p.Status == StockStatus.LOW);
        CriticalCount = Products.Count(p => p.Status == StockStatus.CRITICAL);
        NegativeCount = Products.Count(p => p.Status == StockStatus.NEGATIVE);
    }
    
    private async Task LoadSelectedProductDetailsAsync()
    {
        if (SelectedProduct == null)
        {
            SelectedProductDetails = null;
            SelectedAliases.Clear();
            SelectedBomLinks.Clear();
            RecentTransactions.Clear();
            return;
        }
        
        try
        {
            var details = await _productService.GetProductByIdAsync(SelectedProduct.Id);
            if (details != null)
            {
                SelectedProductDetails = details;
                SyncCollection(SelectedAliases, details.Aliases);
                SyncCollection(SelectedBomLinks, details.BomLinks);
            }

            var history = await _transactionService.GetTransactionHistoryAsync(
                SelectedProduct.Id,
                null,
                null,
                null,
                limit: 20);
            SyncCollection(RecentTransactions, history);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки деталей товара: {ex.Message}");
        }
    }
    
    private async Task ExecuteStockOperationAsync(TransactionKind kind)
    {
        if (SelectedProduct == null)
        {
            return;
        }

        var dialog = new CRM.App.Wpf.Views.Warehouse.Dialogs.StockOperationDialog(kind);
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var input = dialog.Result;

            switch (kind)
            {
                case TransactionKind.IN:
                    await _transactionService.IncomingAsync(SelectedProduct.Id, input.Value, input.Reference, input.Comment);
                    break;
                case TransactionKind.OUT:
                    await _transactionService.OutgoingAsync(SelectedProduct.Id, input.Value, input.Reference, input.Comment);
                    break;
                case TransactionKind.ADJUST:
                    await _transactionService.AdjustAsync(SelectedProduct.Id, input.Value, input.Comment);
                    break;
                case TransactionKind.RESERVE:
                    await _transactionService.ReserveAsync(SelectedProduct.Id, input.Value, input.Reference, input.Comment);
                    break;
                case TransactionKind.RELEASE:
                    await _transactionService.ReleaseReserveAsync(SelectedProduct.Id, input.Value, input.Reference, input.Comment);
                    break;
            }

            await SearchAsync();
            await LoadSelectedProductDetailsAsync();
            CommandManager.InvalidateRequerySuggested();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка операции: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task UndoLastOperationAsync()
    {
        try
        {
            var undone = await _transactionService.UndoLastOperationAsync();
            if (!undone)
            {
                MessageBox.Show("Нет операции для отмены.", "Undo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await SearchAsync();
            await LoadSelectedProductDetailsAsync();
            CommandManager.InvalidateRequerySuggested();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось отменить операцию: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CanExecuteOperation() => SelectedProduct != null;

    private void ShowHistory()
    {
        if (RecentTransactions.Count == 0)
        {
            MessageBox.Show("История пока пуста.", "История", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var historyText = string.Join(Environment.NewLine,
            RecentTransactions.Select(t => $"{t.CreatedAt:g} — {t.Kind} ({t.QtyChange}) {t.Reference} {t.Comment}"));

        MessageBox.Show(historyText, "История последних операций", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SyncCollection<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}
