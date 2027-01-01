using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.ViewModels;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly Dictionary<DialogViewModelBase, DialogWindow> _dialogWindows = new();
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(3.2) };

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.Dialogs.CollectionChanged += OnDialogsCollectionChanged;
        _viewModel.ToastRequested += OnToastRequested;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            _viewModel.HideToast();
        };
        Closing += (_, _) =>
        {
            foreach (var window in _dialogWindows.Values.ToList())
                window.CloseFromModel();
            _dialogWindows.Clear();
        };

        var startupFile = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(startupFile) && File.Exists(startupFile))
            _viewModel.OpenPath(startupFile);
    }

    private void MenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Models.MenuItemViewModel item } && item.IsEnabled)
            item.Action?.Invoke();
    }

    private void OnDialogsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => SyncDialogWindows();

    private void OnToastRequested() 
    {
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsFileMenuOpen) && Vm.IsFileMenuOpen)
            BuildFileMenu();
        else if (e.PropertyName == nameof(MainViewModel.IsEditMenuOpen) && Vm.IsEditMenuOpen)
            BuildEditMenu();
    }

    private void SyncDialogWindows()
    {
        foreach (var pair in _dialogWindows.Where(p => !_viewModel.Dialogs.Contains(p.Key)).ToList())
        {
            _dialogWindows.Remove(pair.Key);
            pair.Value.CloseFromModel();
        }

        foreach (var dialog in _viewModel.Dialogs.ToList())
        {
            if (_dialogWindows.ContainsKey(dialog))
                continue;
            var window = new DialogWindow { DataContext = dialog };
            _dialogWindows[dialog] = window;
            window.Closed += (_, _) => _dialogWindows.Remove(dialog);
            window.Show();
        }
    }

    private MainViewModel Vm => _viewModel;

    private void MinimizeButton_OnClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeButton_OnClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void MainWindow_OnStateChanged(object? sender, EventArgs e)
    {
        if (MaximizeIcon is null || MaximizeButton is null)
            return;
        var maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.IconKey = maximized ? "restore" : "maximize";
        MaximizeButton.ToolTip = maximized ? "还原" : "最大化";
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Close();

    private void Window_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key == Key.F)
        {
            Vm.RequestFocusFind();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            var focused = Keyboard.FocusedElement as DependencyObject;
            var matrix = FindAncestor<Controls.BitMatrixControl>(focused);
            if (matrix is { IsDragging: true })
                return;
            if (Vm.IsFileMenuOpen || Vm.IsEditMenuOpen || Vm.IsContextMenuOpen)
            {
                Vm.CloseMenus();
                e.Handled = true;
            }
        }
    }

    private void Window_OnPreviewDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;
        Vm.BeginFileDrag();
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void Window_OnPreviewDragLeave(object sender, DragEventArgs e)
    {
        var position = e.GetPosition(this);
        if (position.X <= 0 || position.Y <= 0 || position.X >= ActualWidth || position.Y >= ActualHeight)
            Vm.EndFileDrag();
    }

    private void Window_OnDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;
        Vm.EndFileDrag();
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            Vm.ImportFile(files[0]);
    }

    private void Window_OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
            return;
        if (FindAncestor<TextBoxBase>(source) is not null || FindAncestor<ComboBox>(source) is not null)
            return;

        var commRow = FindDataContext<CommRowViewModel>(source);
        if (commRow is not null && !commRow.IsSeparator && commRow.MessageId is uint commMsgId)
        {
            var msg = Vm.Document.FindMessage(commMsgId);
            var sig = msg?.FindSignal(commRow.SignalName ?? string.Empty);
            if (msg is not null && sig is not null)
                ShowSignalContextMenu(msg, sig);
            e.Handled = true;
            return;
        }

        var messageRow = FindDataContext<MessageRowViewModel>(source);
        if (messageRow is not null)
        {
            ShowMessageContextMenu(messageRow.Message);
            e.Handled = true;
            return;
        }

        var signalRowOutside = FindDataContext<SignalRowViewModel>(source);
        if (signalRowOutside is not null)
        {
            ShowSignalContextMenu(signalRowOutside.Message, signalRowOutside.Signal);
            e.Handled = true;
            return;
        }

        var treeRow = FindDataContext<TreeRowViewModel>(source);
        if (treeRow is not null)
        {
            if (treeRow.Kind == TreeRowKind.Signal)
            {
                var msg = Vm.Document.FindMessage(treeRow.MessageId);
                var sig = msg?.FindSignal(treeRow.SignalName ?? string.Empty);
                if (msg is not null && sig is not null)
                    ShowSignalContextMenu(msg, sig);
                e.Handled = true;
                return;
            }

            if (treeRow.Kind == TreeRowKind.Message)
            {
                var msg = Vm.Document.FindMessage(treeRow.MessageId);
                if (msg is not null)
                    ShowMessageContextMenu(msg);
                e.Handled = true;
                return;
            }
        }

        ShowGeneralContextMenu();
        e.Handled = true;
    }

    private static T? FindAncestor<T>(DependencyObject? source) where T : DependencyObject
    {
        var current = source;
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private static T? FindDataContext<T>(DependencyObject? source) where T : class
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is T match)
                return match;
            if (current is FrameworkContentElement fce && fce.DataContext is T contentMatch)
                return contentMatch;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

}
