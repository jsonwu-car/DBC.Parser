using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Views;

public partial class MessageLayoutTabView : UserControl
{
    public MessageLayoutTabView()
    {
        InitializeComponent();
        Matrix.SignalSelected += sig => Vm?.SetLayoutSelection(sig);
        Matrix.SignalEditRequested += sig => Vm?.OpenSignal(sig);
        Matrix.DragStarted += sig => Vm?.BeginDrag(sig);
        Matrix.DragMovePreview += (sig, start) => Vm?.PreviewDragMove(sig, start);
        Matrix.DragCompleted += (sig, moved, canceled, original) => Vm?.CompleteDrag(sig, moved, canceled, original);
        Matrix.StepKeyRequested += delta => Vm?.StepSelectedStart(delta);
    }

    private MessageDialogViewModel? Vm => DataContext as MessageDialogViewModel;

    private void StepStartMinus_OnClick(object sender, RoutedEventArgs e) => Vm?.StepStart(-1);
    private void StepStartPlus_OnClick(object sender, RoutedEventArgs e) => Vm?.StepStart(1);
    private void StepLengthMinus_OnClick(object sender, RoutedEventArgs e) => Vm?.StepLength(-1);
    private void StepLengthPlus_OnClick(object sender, RoutedEventArgs e) => Vm?.StepLength(1);
    private void SetIntel_OnClick(object sender, RoutedEventArgs e) => Vm?.SetByteOrder(DbcByteOrder.LittleEndian);
    private void SetMotorola_OnClick(object sender, RoutedEventArgs e) => Vm?.SetByteOrder(DbcByteOrder.BigEndian);
    private void AutoArrange_OnClick(object sender, RoutedEventArgs e) => Vm?.AutoArrange();
    private void ToFront_OnClick(object sender, RoutedEventArgs e) => Vm?.ToFront();
    private void ToBack_OnClick(object sender, RoutedEventArgs e) => Vm?.ToBack();
    private void AddSignal_OnClick(object sender, RoutedEventArgs e) => Vm?.AddSignal();

    private void RemoveSignal_OnClick(object sender, RoutedEventArgs e)
    {
        var vm = Vm;
        if (vm?.Message is null || vm.Main.SelectedSignal is null)
            return;
        var sig = vm.Main.SelectedSignal;
        if (!UiDialogs.Confirm(vm.Main, $"Delete signal '{sig.Name}' from message '{vm.Message.Name}'?"))
            return;
        vm.RemoveSignal();
    }

    private void Layout_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var vm = Vm;
        if (vm is null)
            return;
        var focused = Keyboard.FocusedElement as DependencyObject;
        if (FindAncestor<TextBoxBase>(focused) is not null || FindAncestor<ComboBox>(focused) is not null || FindAncestor<BitMatrixControl>(focused) is not null)
            return;
        int? delta = e.Key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -8,
            Key.Down => 8,
            _ => null
        };
        if (delta is null)
            return;
        vm.StepSelectedStart(delta.Value);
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
}
