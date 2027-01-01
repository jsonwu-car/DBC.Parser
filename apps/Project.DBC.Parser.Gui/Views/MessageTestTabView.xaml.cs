using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class MessageTestTabView : UserControl
{
    public MessageTestTabView()
    {
        InitializeComponent();
    }

    private void SignalLink_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: TestSignalRowViewModel row })
            return;
        var test = (DataContext as MessageDialogViewModel)?.Test;
        test?.SelectSignal(row.Signal);
    }

    private MessageTestViewModel? GetTest(object sender) =>
        (sender as FrameworkElement)?.DataContext as MessageTestViewModel
        ?? (DataContext as MessageDialogViewModel)?.Test;

    private void FillZero_OnClick(object sender, RoutedEventArgs e) => GetTest(sender)?.Fill(0);
    private void FillFF_OnClick(object sender, RoutedEventArgs e) => GetTest(sender)?.Fill(1);
    private void FillRandom_OnClick(object sender, RoutedEventArgs e) => GetTest(sender)?.Fill(2);
    private void ResetInitial_OnClick(object sender, RoutedEventArgs e) => GetTest(sender)?.ResetInitial();

    private void CopyHex_OnClick(object sender, RoutedEventArgs e)
    {
        var vm = GetTest(sender);
        if (vm is null)
            return;
        var text = vm.GetHexText();
        try
        {
            Clipboard.SetText(text);
            vm.NotifyHexCopied(text, true);
        }
        catch
        {
            vm.NotifyHexCopied(text, false);
        }
    }
}
