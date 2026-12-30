using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using DBC.Parser.Gui.ViewModels;

namespace DBC.Parser.Gui.Control;

public partial class OverallTreeView : UserControl
{
    private MainViewModel? _subscribed;

    public OverallTreeView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Unsubscribe();
        if (DataContext is MainViewModel vm)
        {
            _subscribed = vm;
            vm.FocusFindRequested += OnFocusFindRequested;
        }
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
            _subscribed.FocusFindRequested -= OnFocusFindRequested;
        _subscribed = null;
    }

    private void OnFocusFindRequested(object? sender, EventArgs e) => Search.FocusInput();

    private void Search_OnSubmitted(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.OpenFindResultsCommand.Execute(null);
    }

    private void RowsHost_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        var source = e.OriginalSource as DependencyObject;
        if (FindAncestor<ButtonBase>(source) is not null)
            return;
        var row = FindRow(source);
        if (row is null)
            return;
        vm.ActivateTreeRow(row, e.ClickCount >= 2);
        e.Handled = true;
    }

    public static TreeRowViewModel? FindRow(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is TreeRowViewModel row)
                return row;
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private static T? FindAncestor<T>(DependencyObject? source) where T : DependencyObject
    {
        var current = source;
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
