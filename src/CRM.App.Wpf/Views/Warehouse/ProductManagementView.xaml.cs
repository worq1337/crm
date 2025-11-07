using System.Windows.Controls;
using CRM.App.Wpf.ViewModels;

namespace CRM.App.Wpf.Views.Warehouse;

public partial class ProductManagementView : UserControl
{
    private readonly ProductManagementViewModel _viewModel;

    public ProductManagementView()
    {
        InitializeComponent();
        _viewModel = new ProductManagementViewModel();
        DataContext = _viewModel;
        Unloaded += (_, _) => _viewModel.Dispose();
    }
}
