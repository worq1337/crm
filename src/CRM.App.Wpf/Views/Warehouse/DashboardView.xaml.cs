using System.Windows.Controls;
using CRM.App.Wpf.ViewModels;

namespace CRM.App.Wpf.Views.Warehouse;

public partial class DashboardView : UserControl
{
    private DashboardViewModel? _viewModel;

    public DashboardView()
    {
        InitializeComponent();
        _viewModel = new DashboardViewModel();
        DataContext = _viewModel;
        
        Unloaded += (s, e) => _viewModel?.Dispose();
    }
}

