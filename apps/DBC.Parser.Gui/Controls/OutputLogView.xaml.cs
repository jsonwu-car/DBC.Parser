using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DBC.Parser.Gui.Controls;

public partial class OutputLogView : UserControl
{
    public OutputLogView()
    {
        InitializeComponent();
        if (LogList.Items is INotifyCollectionChanged collection)
            collection.CollectionChanged += OnItemsChanged;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (LogList.Items.Count == 0)
            return;

        Dispatcher.BeginInvoke(
            DispatcherPriority.Background,
            new Action(() => LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1])));
    }
}
