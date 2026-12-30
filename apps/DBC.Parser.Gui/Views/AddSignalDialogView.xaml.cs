using System.Windows;
using System.Windows.Controls;

namespace DBC.Parser.Gui.Views;

public partial class AddSignalDialogView : UserControl
{
    public AddSignalDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }
}
