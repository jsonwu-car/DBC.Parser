using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DBC.Parser.Gui.Control;

public partial class MiniStepper : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(MiniStepper),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty CanDecrementProperty = DependencyProperty.Register(
        nameof(CanDecrement),
        typeof(bool),
        typeof(MiniStepper),
        new PropertyMetadata(true));

    public static readonly DependencyProperty CanIncrementProperty = DependencyProperty.Register(
        nameof(CanIncrement),
        typeof(bool),
        typeof(MiniStepper),
        new PropertyMetadata(true));

    public static readonly DependencyProperty DecrementCommandProperty = DependencyProperty.Register(
        nameof(DecrementCommand),
        typeof(ICommand),
        typeof(MiniStepper),
        new PropertyMetadata(null));

    public static readonly DependencyProperty IncrementCommandProperty = DependencyProperty.Register(
        nameof(IncrementCommand),
        typeof(ICommand),
        typeof(MiniStepper),
        new PropertyMetadata(null));

    public MiniStepper()
    {
        InitializeComponent();
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public bool CanDecrement
    {
        get => (bool)GetValue(CanDecrementProperty);
        set => SetValue(CanDecrementProperty, value);
    }

    public bool CanIncrement
    {
        get => (bool)GetValue(CanIncrementProperty);
        set => SetValue(CanIncrementProperty, value);
    }

    public ICommand? DecrementCommand
    {
        get => (ICommand?)GetValue(DecrementCommandProperty);
        set => SetValue(DecrementCommandProperty, value);
    }

    public ICommand? IncrementCommand
    {
        get => (ICommand?)GetValue(IncrementCommandProperty);
        set => SetValue(IncrementCommandProperty, value);
    }

    private void Input_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box)
            return;
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        Keyboard.ClearFocus();
        e.Handled = true;
    }
}
