using System;
using System.Windows;
using System.Windows.Input;
using CRM.App.Wpf.ViewModels;

namespace CRM.App.Wpf.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        
        // Установить Enter как горячую клавишу для открытия активной плитки
        KeyDown += (s, e) =>
        {
            if (e.Key == Key.Enter)
            {
                WarehouseModule_Click(this, null!);
            }
        };
    }

    private void WarehouseModule_Click(object sender, MouseButtonEventArgs? e)
    {
        // Открыть окно склада
        var warehouseWindow = new Warehouse.WarehouseWindow();
        warehouseWindow.Show();
        this.Close();
    }

    private void Version_Click(object sender, MouseButtonEventArgs e)
    {
        MessageBox.Show(
            "CRM Склад\nВерсия 0.1.0\n\nЛокальное десктоп-приложение для управления складом",
            "О программе",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void WarehouseTile_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        // Простой эффект при наведении - увеличение
        TruckScale.ScaleX = 1.05;
        TruckScale.ScaleY = 1.05;
    }

    private void WarehouseTile_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        // Возврат к нормальному размеру
        TruckScale.ScaleX = 1.0;
        TruckScale.ScaleY = 1.0;
    }
}
