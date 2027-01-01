using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Project.DBC.Parser.Gui.Views;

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

    public event RoutedEventHandler? DecrementRequested;
    public event RoutedEventHandler? IncrementRequested;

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

    private void Decrement_OnClick(object sender, RoutedEventArgs e)
    {
        if (CanDecrement)
            DecrementRequested?.Invoke(this, e);
    }

    private void Increment_OnClick(object sender, RoutedEventArgs e)
    {
        if (CanIncrement)
            IncrementRequested?.Invoke(this, e);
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
