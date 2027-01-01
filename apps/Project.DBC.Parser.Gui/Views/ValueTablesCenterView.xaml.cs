using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.Models;

namespace Project.DBC.Parser.Gui.Views;

public partial class ValueTablesCenterView : UserControl
{
    public ValueTablesCenterView()
    {
        InitializeComponent();
    }

    private void AddRowButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ValueTableCardViewModel card })
            card.Owner.AddValueTableRow(card.Table);
    }

    private void DeleteTableButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ValueTableCardViewModel card })
            return;
        if (!UiDialogs.Confirm(card.Owner, $"Delete value table '{card.Table.Name}'?"))
            return;
        card.Owner.RemoveValueTable(card.Table);
    }

    private void RemoveRowButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ValueTableValueRowViewModel row })
            return;
        row.Owner.RemoveValueTableRow(row.Table, row.Key);
    }
}
