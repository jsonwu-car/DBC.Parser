using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class MessageReceiversTabView : UserControl
{
    public MessageReceiversTabView()
    {
        InitializeComponent();
        RowsList.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnRowsScrollChanged));
    }

    private void OnRowsScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource is ScrollViewer sv && HeaderOffset is not null)
            HeaderOffset.X = -sv.HorizontalOffset;
    }

    private void ReceiverCell_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ReceiverCellViewModel cell })
            cell.Main.ToggleReceiver(cell.Message, cell.Signal, cell.NodeName);
    }
}
