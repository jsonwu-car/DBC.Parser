using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.ViewModels.Dialogs;

namespace DBC.Parser.Gui.Views;

public partial class CommMatrixDialogView : UserControl
{
    public CommMatrixDialogView()
    {
        InitializeComponent();
    }

    private void MatrixScroll_OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (HeaderOffset is not null)
            HeaderOffset.X = -MatrixScroll.HorizontalOffset;
    }

    private void RowsHost_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not CommMatrixDialogViewModel vm)
            return;
        var row = FindRow(e.OriginalSource as DependencyObject);
        if (row is null || row.IsSeparator)
            return;
        if (e.ClickCount >= 2)
            vm.OpenRow(row);
        else
            vm.SelectRow(row);
        e.Handled = true;
    }

    private static CommRowViewModel? FindRow(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is CommRowViewModel row)
                return row;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
