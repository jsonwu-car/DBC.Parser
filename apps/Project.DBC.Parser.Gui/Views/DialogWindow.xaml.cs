using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Models;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Views;

public partial class DialogWindow : Window
{
    private bool _closedFromModel;
    private bool _closed;

    public DialogWindow()
    {
        InitializeComponent();
    }

    public DialogViewModelBase? DialogViewModel => DataContext as DialogViewModelBase;

    public void CloseFromModel()
    {
        if (_closedFromModel || _closed)
            return;
        _closedFromModel = true;
        if (IsVisible)
            Close();
    }

    private void MinimizeButton_OnClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeButton_OnClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Close();

    private void Window_OnStateChanged(object? sender, EventArgs e)
    {
        if (MaximizeIcon is null || MaximizeButton is null)
            return;
        var maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.IconKey = maximized ? "restore" : "maximize";
        MaximizeButton.ToolTip = maximized ? "还原" : "最大化";
    }

    private void Window_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void Window_OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not DialogViewModelBase dialog || e.OriginalSource is not DependencyObject source)
            return;
        if (FindAncestor<TextBoxBase>(source) is not null || FindAncestor<ComboBox>(source) is not null)
            return;

        var signalRow = FindDataContext<SignalRowViewModel>(source);
        if (signalRow is not null)
        {
            OpenSignalContextMenu(dialog.Main, signalRow.Message, signalRow.Signal);
            e.Handled = true;
            return;
        }

        if (dialog is MessageDialogViewModel messageDialog && dialog.Main.MsgTab == MessageTab.Signals && messageDialog.Message is not null)
        {
            var menu = new ContextMenu();
            var item = new MenuItem { Header = "New Signal…" };
            item.Click += (_, _) => dialog.Main.OpenAddSignalDialog(messageDialog.Message);
            menu.Items.Add(item);
            menu.PlacementTarget = this;
            menu.IsOpen = true;
            e.Handled = true;
        }
    }

    private static void OpenSignalContextMenu(MainViewModel main, DbcMessage message, DbcSignal signal)
    {
        main.SelectSignal(message, signal);
        var menu = new ContextMenu();
        var edit = new MenuItem { Header = "Edit Signal…" };
        edit.Click += (_, _) => main.OpenSignalDialog(message, signal);
        var delete = new MenuItem { Header = "Delete Signal" };
        delete.Click += (_, _) =>
        {
            if (UiDialogs.Confirm(main, $"Delete signal '{signal.Name}' from message '{message.Name}'?"))
                main.DeleteSignal(message, signal);
        };
        menu.Items.Add(edit);
        menu.Items.Add(delete);
        menu.IsOpen = true;
    }

    private void Window_OnClosed(object? sender, EventArgs e)
    {
        _closed = true;
        if (!_closedFromModel && DataContext is DialogViewModelBase vm)
            vm.Main.CloseDialog(vm);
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
