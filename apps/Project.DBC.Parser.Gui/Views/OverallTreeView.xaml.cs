using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.ViewModels;

namespace Project.DBC.Parser.Gui.Views;

public partial class OverallTreeView : UserControl
{
    private MainViewModel? _subscribed;
    private string? _lastClickKey;
    private DateTime _lastClickTime;
    private DispatcherTimer? _singleClickTimer;
    private TreeRowViewModel? _pendingRow;
    private string? _pendingKey;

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
        StopSingleClickTimer();
        if (_subscribed is not null)
            _subscribed.FocusFindRequested -= OnFocusFindRequested;
        _subscribed = null;
    }

    private void OnFocusFindRequested(object? sender, EventArgs e) => Search.FocusInput();

    private void Search_OnSubmitted(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.OpenSingletonDialog(DialogKind.FindResults);
    }

    private void RowsHost_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        var source = e.OriginalSource as DependencyObject;
        if (FindAncestor<ButtonBase>(source) is not null)
        {
            var caretRow = FindRow(source);
            if (caretRow is not null)
            {
                if (caretRow.Kind == TreeRowKind.Message)
                    vm.ToggleTreeMessage(caretRow.MessageId);
                else if (!string.IsNullOrEmpty(caretRow.SectionKey))
                    vm.ToggleTreeSection(caretRow.SectionKey);
                e.Handled = true;
            }
            return;
        }
        var row = FindRow(source);
        if (row is null)
            return;

        var key = $"{row.Kind}:{row.MessageId}:{row.SignalName}:{row.Category}:{row.Label}";
        var now = DateTime.UtcNow;
        var isDouble = e.ClickCount >= 2
                       || _pendingKey == key
                       || (_lastClickKey == key && (now - _lastClickTime).TotalMilliseconds < 700);
        if (isDouble)
        {
            StopSingleClickTimer();
            _lastClickKey = null;
            _lastClickTime = default;
            vm.ActivateTreeRow(row, true);
            e.Handled = true;
            return;
        }

        _lastClickKey = key;
        _lastClickTime = now;

        if (row.Kind is not (TreeRowKind.Message or TreeRowKind.Signal))
        {
            StopSingleClickTimer();
            vm.ActivateTreeRow(row, false);
            e.Handled = true;
            return;
        }

        StopSingleClickTimer();
        _pendingRow = row;
        _pendingKey = key;
        _singleClickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        _singleClickTimer.Tick += (_, _) =>
        {
            var pending = _pendingRow;
            StopSingleClickTimer();
            if (pending is not null && DataContext is MainViewModel currentVm)
                currentVm.ActivateTreeRow(pending, false);
        };
        _singleClickTimer.Start();
        e.Handled = true;
    }

    private void StopSingleClickTimer()
    {
        if (_singleClickTimer is not null)
        {
            _singleClickTimer.Stop();
            _singleClickTimer = null;
        }

        _pendingRow = null;
        _pendingKey = null;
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
