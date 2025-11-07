using System.Windows;
using CRM.Domain.Enums;

namespace CRM.App.Wpf.Views.Warehouse.Dialogs;

public partial class StockOperationDialog : Window
{
    public TransactionKind OperationKind { get; }
    public StockOperationDialogResult Result { get; private set; } = new();

    public StockOperationDialog(TransactionKind kind)
    {
        InitializeComponent();
        OperationKind = kind;
        ConfigureView();
        QuantityInput.Focus();
    }

    private void ConfigureView()
    {
        TitleText.Text = OperationKind switch
        {
            TransactionKind.IN => "Приход товара",
            TransactionKind.OUT => "Отгрузка / Списание",
            TransactionKind.ADJUST => "Корректировка остатков",
            TransactionKind.RESERVE => "Резервирование",
            TransactionKind.RELEASE => "Снятие резерва",
            _ => "Операция"
        };

        var isAdjust = OperationKind == TransactionKind.ADJUST;

        QuantityLabel.Text = isAdjust ? "Целевой остаток" : "Количество (шт)";
        QuantityHint.Text = isAdjust
            ? "Введйте новый фактический остаток (целое число ≥ 0)"
            : "Введйте количество для операции (целое число > 0)";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(QuantityInput.Text, out var value))
        {
            MessageBox.Show("Введите корректное целое число.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (OperationKind == TransactionKind.ADJUST)
        {
            if (value < 0)
            {
                MessageBox.Show("Целевой остаток не может быть отрицательным.", "Ошибка", MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else
        {
            if (value <= 0)
            {
                MessageBox.Show("Количество должно быть больше 0.", "Ошибка", MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }

        Result = new StockOperationDialogResult
        {
            Value = value,
            Reference = string.IsNullOrWhiteSpace(ReferenceInput.Text) ? null : ReferenceInput.Text.Trim(),
            Comment = string.IsNullOrWhiteSpace(CommentInput.Text) ? null : CommentInput.Text.Trim()
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

public class StockOperationDialogResult
{
    public int Value { get; set; }
    public string? Reference { get; set; }
    public string? Comment { get; set; }
}
