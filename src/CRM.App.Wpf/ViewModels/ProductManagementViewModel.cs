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
using CRM.Domain.Models;
using CRM.Services;
using CRM.App.Wpf.Services;

namespace CRM.App.Wpf.ViewModels;

public class ProductManagementViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly WarehouseDbContext _context;
    private readonly ProductService _productService;
    private readonly AliasService _aliasService;
    private readonly BomService _bomService;
    private readonly CsvService _csvService;

    private bool _isBusy;
    private string _statusMessage = string.Empty;
    private ProductGroupDto? _selectedRadio;
    private ProductGroupDto? _selectedAccessory;
    private EditableProduct _radioEditor = new();
    private EditableProduct _accessoryEditor = new();
    private string _newAlias = string.Empty;
    private ProductAliasDto? _selectedAlias;
    private int? _selectedBomAccessoryId;
    private int _bomQuantity = 1;
    private bool _bomRequired = true;
    private BomLinkDto? _selectedBomLink;

    public ProductManagementViewModel()
    {
        _context = new WarehouseDbContext();
        _productService = new ProductService(_context);
        _aliasService = new AliasService(_context);
        _bomService = new BomService(_context);
        _csvService = new CsvService(_context);

        Radios = new ObservableCollection<ProductGroupDto>();
        Accessories = new ObservableCollection<ProductGroupDto>();
        AvailableAccessories = new ObservableCollection<ProductGroupDto>();
        Aliases = new ObservableCollection<ProductAliasDto>();
        BomLinks = new ObservableCollection<BomLinkDto>();

        RefreshCommand = new RelayCommand(async _ => await LoadDataAsync());
        CreateRadioCommand = new RelayCommand(_ => StartCreateRadio());
        SaveRadioCommand = new RelayCommand(async _ => await SaveRadioAsync(), _ => RadioEditor.IsValid);
        ArchiveRadioCommand = new RelayCommand(async _ => await ArchiveSelectedAsync(true), _ => SelectedRadio != null && !SelectedRadio.IsArchived);
        UnarchiveRadioCommand = new RelayCommand(async _ => await ArchiveSelectedAsync(false), _ => SelectedRadio != null && SelectedRadio.IsArchived);

        CreateAccessoryCommand = new RelayCommand(_ => StartCreateAccessory());
        SaveAccessoryCommand = new RelayCommand(async _ => await SaveAccessoryAsync(), _ => AccessoryEditor.IsValid);
        ArchiveAccessoryCommand = new RelayCommand(async _ => await ArchiveSelectedAccessoryAsync(true), _ => SelectedAccessory != null && !SelectedAccessory.IsArchived);
        UnarchiveAccessoryCommand = new RelayCommand(async _ => await ArchiveSelectedAccessoryAsync(false), _ => SelectedAccessory != null && SelectedAccessory.IsArchived);

        AddAliasCommand = new RelayCommand(async _ => await AddAliasAsync(), _ => SelectedRadio != null && !string.IsNullOrWhiteSpace(NewAlias));
        RemoveAliasCommand = new RelayCommand(async _ => await RemoveAliasAsync(), _ => SelectedAlias != null);

        AddBomCommand = new RelayCommand(async _ => await AddBomAsync(), _ => SelectedRadio != null && SelectedBomAccessoryId.HasValue && BomQuantity > 0);
        RemoveBomCommand = new RelayCommand(async _ => await RemoveBomAsync(), _ => SelectedBomLink != null);
        ExportCsvCommand = new RelayCommand(async _ => await ExportCsvAsync());
        ImportCsvCommand = new RelayCommand(async _ => await ImportCsvAsync());

        _ = LoadDataAsync();
    }

    public ObservableCollection<ProductGroupDto> Radios { get; }
    public ObservableCollection<ProductGroupDto> Accessories { get; }
    public ObservableCollection<ProductGroupDto> AvailableAccessories { get; }
    public ObservableCollection<ProductAliasDto> Aliases { get; }
    public ObservableCollection<BomLinkDto> BomLinks { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public ProductGroupDto? SelectedRadio
    {
        get => _selectedRadio;
        set
        {
            _selectedRadio = value;
            OnPropertyChanged();
            _ = LoadSelectedRadioAsync();
        }
    }

    public ProductGroupDto? SelectedAccessory
    {
        get => _selectedAccessory;
        set
        {
            _selectedAccessory = value;
            OnPropertyChanged();
            _ = LoadSelectedAccessoryAsync();
        }
    }

    public EditableProduct RadioEditor
    {
        get => _radioEditor;
        private set
        {
            _radioEditor = value;
            OnPropertyChanged();
        }
    }

    public EditableProduct AccessoryEditor
    {
        get => _accessoryEditor;
        private set
        {
            _accessoryEditor = value;
            OnPropertyChanged();
        }
    }

    public string NewAlias
    {
        get => _newAlias;
        set
        {
            _newAlias = value;
            OnPropertyChanged();
        }
    }

    public ProductAliasDto? SelectedAlias
    {
        get => _selectedAlias;
        set
        {
            _selectedAlias = value;
            OnPropertyChanged();
        }
    }

    public int? SelectedBomAccessoryId
    {
        get => _selectedBomAccessoryId;
        set
        {
            _selectedBomAccessoryId = value;
            OnPropertyChanged();
        }
    }

    public int BomQuantity
    {
        get => _bomQuantity;
        set
        {
            _bomQuantity = value;
            OnPropertyChanged();
        }
    }

    public bool BomRequired
    {
        get => _bomRequired;
        set
        {
            _bomRequired = value;
            OnPropertyChanged();
        }
    }

    public BomLinkDto? SelectedBomLink
    {
        get => _selectedBomLink;
        set
        {
            _selectedBomLink = value;
            OnPropertyChanged();
        }
    }

    public ICommand RefreshCommand { get; }
    public ICommand CreateRadioCommand { get; }
    public ICommand SaveRadioCommand { get; }
    public ICommand ArchiveRadioCommand { get; }
    public ICommand UnarchiveRadioCommand { get; }
    public ICommand CreateAccessoryCommand { get; }
    public ICommand SaveAccessoryCommand { get; }
    public ICommand ArchiveAccessoryCommand { get; }
    public ICommand UnarchiveAccessoryCommand { get; }
    public ICommand AddAliasCommand { get; }
    public ICommand RemoveAliasCommand { get; }
    public ICommand AddBomCommand { get; }
    public ICommand RemoveBomCommand { get; }
    public ICommand ExportCsvCommand { get; }
    public ICommand ImportCsvCommand { get; }

    private async Task LoadDataAsync()
    {
        try
        {
            IsBusy = true;
            var radios = await _productService.GetProductsByTypeAsync(ProductType.Radio, includeArchived: true);
            var accessories = await _productService.GetProductsByTypeAsync(ProductType.Accessory, includeArchived: true);

            SyncCollection(Radios, radios);
            SyncCollection(Accessories, accessories);
            SyncCollection(AvailableAccessories, accessories.Where(a => !a.IsArchived));
            SetStatus("Данные обновлены");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки списка товаров: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSelectedRadioAsync()
    {
        if (SelectedRadio == null)
        {
            RadioEditor = new EditableProduct { Type = ProductType.Radio };
            Aliases.Clear();
            BomLinks.Clear();
            return;
        }

        try
        {
            var details = await _productService.GetProductByIdAsync(SelectedRadio.Id);
            if (details == null) return;

            RadioEditor = EditableProduct.FromDto(details);
            SyncCollection(Aliases, details.Aliases);
            SyncCollection(BomLinks, details.BomLinks);
            SetStatus($"Открыта рация «{details.UnifiedName}»");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки карточки товара: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadSelectedAccessoryAsync()
    {
        if (SelectedAccessory == null)
        {
            AccessoryEditor = new EditableProduct { Type = ProductType.Accessory };
            return;
        }

        try
        {
            var details = await _productService.GetProductByIdAsync(SelectedAccessory.Id);
            if (details == null) return;

            AccessoryEditor = EditableProduct.FromDto(details);
            SetStatus($"Открыто комплектующее «{details.UnifiedName}»");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки карточки комплектующего: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StartCreateRadio()
    {
        SelectedRadio = null;
        RadioEditor = new EditableProduct
        {
            Type = ProductType.Radio,
            IsNew = true
        };
    }

    private void StartCreateAccessory()
    {
        SelectedAccessory = null;
        AccessoryEditor = new EditableProduct
        {
            Type = ProductType.Accessory,
            IsNew = true
        };
    }

    private async Task SaveRadioAsync()
    {
        int targetId = RadioEditor.Id;
        var editor = RadioEditor;

        await SaveProductAsync(RadioEditor, async product =>
        {
            if (product.IsNew)
            {
                var entity = await _productService.CreateProductAsync(product.ToModel());
                product.Id = entity.Id;
                product.IsNew = false;
            }
            else
            {
                await _productService.UpdateProductAsync(product.ToModel(product.Id));
            }

            targetId = product.Id;
        });

        SelectedRadio = Radios.FirstOrDefault(r => r.Id == targetId);
    }

    private async Task SaveAccessoryAsync()
    {
        int targetId = AccessoryEditor.Id;

        await SaveProductAsync(AccessoryEditor, async product =>
        {
            if (product.IsNew)
            {
                var entity = await _productService.CreateProductAsync(product.ToModel());
                product.Id = entity.Id;
                product.IsNew = false;
            }
            else
            {
                await _productService.UpdateProductAsync(product.ToModel(product.Id));
            }

            targetId = product.Id;
        });

        SelectedAccessory = Accessories.FirstOrDefault(a => a.Id == targetId);
    }

    private async Task SaveProductAsync(EditableProduct editor, Func<EditableProduct, Task> saveAction)
    {
        try
        {
            IsBusy = true;
            await saveAction(editor);
            await LoadDataAsync();
            SetStatus("Изменения сохранены");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ArchiveSelectedAsync(bool archive)
    {
        if (SelectedRadio == null) return;
        try
        {
            if (archive)
                await _productService.ArchiveProductAsync(SelectedRadio.Id);
            else
                await _productService.UnarchiveProductAsync(SelectedRadio.Id);

            await LoadDataAsync();
            SetStatus($"Комплектующее {(archive ? "перемещено в архив" : "восстановлено")}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка изменения статуса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task ArchiveSelectedAccessoryAsync(bool archive)
    {
        if (SelectedAccessory == null) return;
        try
        {
            if (archive)
                await _productService.ArchiveProductAsync(SelectedAccessory.Id);
            else
                await _productService.UnarchiveProductAsync(SelectedAccessory.Id);

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка изменения статуса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task AddAliasAsync()
    {
        if (SelectedRadio == null || string.IsNullOrWhiteSpace(NewAlias)) return;
        try
        {
            await _aliasService.AddAliasAsync(SelectedRadio.Id, NewAlias.Trim());
            NewAlias = string.Empty;
            await LoadSelectedRadioAsync();
            SetStatus("Синоним добавлен");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка добавления синонима: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RemoveAliasAsync()
    {
        if (SelectedAlias == null) return;
        try
        {
            await _aliasService.DeleteAliasAsync(SelectedAlias.Id);
            await LoadSelectedRadioAsync();
            SetStatus("Синоним удален");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления синонима: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task AddBomAsync()
    {
        if (SelectedRadio == null || !SelectedBomAccessoryId.HasValue) return;
        try
        {
            await _bomService.AddBomLinkAsync(SelectedRadio.Id, SelectedBomAccessoryId.Value, BomQuantity, BomRequired);
            await LoadSelectedRadioAsync();
            SetStatus("Комплектующее добавлено");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка добавления комплектующего: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RemoveBomAsync()
    {
        if (SelectedBomLink == null) return;
        if (MessageBox.Show($"Удалить комплектующее «{SelectedBomLink.AccessoryName}»?",
                "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }
        try
        {
            await _bomService.RemoveBomLinkAsync(SelectedBomLink.Id);
            await LoadSelectedRadioAsync();
            SetStatus("Комплектующее удалено");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления комплектующего: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task ExportCsvAsync()
    {
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV файлы (*.csv)|*.csv",
                FileName = $"products-{DateTime.Now:yyyyMMdd}.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            await _csvService.ExportProductsAsync(dialog.FileName);
            SetStatus($"Экспорт завершен: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task ImportCsvAsync()
    {
        try
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "CSV файлы (*.csv)|*.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            var count = await _csvService.ImportProductsAsync(dialog.FileName);
            await LoadDataAsync();
            SetStatus($"Импортировано записей: {count}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void SyncCollection<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    private void SetStatus(string message)
    {
        StatusMessage = $"{DateTime.Now:HH:mm:ss} — {message}";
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

public class EditableProduct : INotifyPropertyChanged
{
    private int _id;
    private ProductType _type;
    private string _unifiedName = string.Empty;
    private string? _brand;
    private string? _model;
    private string? _sku;
    private string _unit = "шт";
    private int _minStock;
    private bool _isArchived;
    private bool _isNew;

    public int Id
    {
        get => _id;
        set { _id = value; OnPropertyChanged(); }
    }

    public ProductType Type
    {
        get => _type;
        set { _type = value; OnPropertyChanged(); }
    }

    public string UnifiedName
    {
        get => _unifiedName;
        set { _unifiedName = value; OnPropertyChanged(); }
    }

    public string? Brand
    {
        get => _brand;
        set { _brand = value; OnPropertyChanged(); }
    }

    public string? Model
    {
        get => _model;
        set { _model = value; OnPropertyChanged(); }
    }

    public string? Sku
    {
        get => _sku;
        set { _sku = value; OnPropertyChanged(); }
    }

    public string Unit
    {
        get => _unit;
        set { _unit = value; OnPropertyChanged(); }
    }

    public int MinStock
    {
        get => _minStock;
        set { _minStock = value; OnPropertyChanged(); }
    }

    public bool IsArchived
    {
        get => _isArchived;
        set { _isArchived = value; OnPropertyChanged(); }
    }

    public bool IsNew
    {
        get => _isNew;
        set { _isNew = value; OnPropertyChanged(); }
    }

    public bool IsValid => !string.IsNullOrWhiteSpace(UnifiedName);

    public static EditableProduct FromDto(ProductGroupDto dto)
    {
        return new EditableProduct
        {
            Id = dto.Id,
            UnifiedName = dto.UnifiedName,
            Brand = dto.Brand,
            Model = dto.Model,
            Sku = dto.Sku,
            Unit = dto.Unit,
            MinStock = dto.MinStock,
            Type = dto.Type,
            IsArchived = dto.IsArchived,
            IsNew = false
        };
    }

    public ProductGroup ToModel(int existingId = 0)
    {
        return new ProductGroup
        {
            Id = existingId == 0 ? Id : existingId,
            UnifiedName = UnifiedName,
            Brand = Brand,
            Model = Model,
            Sku = Sku,
            Unit = Unit,
            MinStock = MinStock,
            Type = Type,
            IsArchived = IsArchived
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
