using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.ViewModels;
using DBC.Parser.Gui.ViewModels.Dialogs;

namespace DBC.Parser.Gui;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        var startupFile = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(startupFile) && File.Exists(startupFile))
            _viewModel.OpenPath(startupFile);
    }

    private MainViewModel Vm => _viewModel;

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
            var matrix = FindAncestor<Control.BitMatrixControl>(focused);
            if (matrix is { IsDragging: true })
                return;
            if (Vm.HasDialogs)
            {
                Vm.CloseTopDialog();
                e.Handled = true;
            }
            else if (Vm.IsFileMenuOpen || Vm.IsEditMenuOpen || Vm.IsContextMenuOpen)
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

    private void DialogOverlay_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
            return;
        if (FindDialogDataContext(source) is not null)
            return;
        if (Vm.HasDialogs)
        {
            Vm.CloseTopDialog();
            e.Handled = true;
        }
    }

    private void Window_OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
            return;
        if (FindAncestor<TextBoxBase>(source) is not null || FindAncestor<ComboBox>(source) is not null)
            return;

        var dialogVm = FindDialogDataContext(source);
        if (dialogVm is not null)
        {
            var signalRow = FindDataContext<SignalRowViewModel>(source);
            if (signalRow is not null)
            {
                Vm.ShowContextMenuForSignal(signalRow.Message, signalRow.Signal);
                e.Handled = true;
                return;
            }

            if (dialogVm is MessageDialogViewModel messageDialog && Vm.MsgTab == MessageTab.Signals)
            {
                if (messageDialog.Message is not null)
                    Vm.ShowContextMenuForMessageSignalsPage(messageDialog.Message);
            }

            e.Handled = true;
            return;
        }

        var commRow = FindDataContext<CommRowViewModel>(source);
        if (commRow is not null && !commRow.IsSeparator && commRow.MessageId is uint commMsgId)
        {
            var msg = Vm.Document.FindMessage(commMsgId);
            var sig = msg?.FindSignal(commRow.SignalName ?? string.Empty);
            if (msg is not null && sig is not null)
                Vm.ShowContextMenuForSignal(msg, sig);
            e.Handled = true;
            return;
        }

        var messageRow = FindDataContext<MessageRowViewModel>(source);
        if (messageRow is not null)
        {
            Vm.ShowContextMenuForMessage(messageRow.Message);
            e.Handled = true;
            return;
        }

        var signalRowOutside = FindDataContext<SignalRowViewModel>(source);
        if (signalRowOutside is not null)
        {
            Vm.ShowContextMenuForSignal(signalRowOutside.Message, signalRowOutside.Signal);
            e.Handled = true;
            return;
        }

        var treeRow = FindDataContext<TreeRowViewModel>(source);
        if (treeRow is not null)
        {
            if (treeRow.Kind == Data.Enums.TreeRowKind.Signal)
            {
                var msg = Vm.Document.FindMessage(treeRow.MessageId);
                var sig = msg?.FindSignal(treeRow.SignalName ?? string.Empty);
                if (msg is not null && sig is not null)
                    Vm.ShowContextMenuForSignal(msg, sig);
                e.Handled = true;
                return;
            }

            if (treeRow.Kind == Data.Enums.TreeRowKind.Message)
            {
                var msg = Vm.Document.FindMessage(treeRow.MessageId);
                if (msg is not null)
                    Vm.ShowContextMenuForMessage(msg);
                e.Handled = true;
                return;
            }
        }

        Vm.ShowGeneralContextMenu();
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

    private static DialogViewModelBase? FindDialogDataContext(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is DialogViewModelBase match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
