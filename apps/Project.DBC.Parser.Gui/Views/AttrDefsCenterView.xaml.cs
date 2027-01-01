using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.Models;

namespace Project.DBC.Parser.Gui.Views;

public partial class AttrDefsCenterView : UserControl
{
    public AttrDefsCenterView()
    {
        InitializeComponent();
    }

    private void RemoveButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AttrDefRowViewModel row })
            return;
        if (!UiDialogs.Confirm(row.Owner, $"Delete attribute definition '{row.Definition.Name}'? Existing BA_ values are kept in the model but will no longer be described by BA_DEF_."))
            return;
        row.Owner.RemoveAttributeDefinition(row.Definition);
    }
}
