using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Project.DBC.Parser.Gui.Views;

public partial class SearchBox : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(SearchBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(SearchBox),
        new PropertyMetadata("搜索…"));

    public event EventHandler? Submitted;

    public SearchBox()
    {
        InitializeComponent();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public void FocusInput()
    {
        Input.Focus();
        Input.SelectAll();
    }

    private void Input_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Submitted?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Text = string.Empty;
            Input.Clear();
            e.Handled = true;
        }
    }

    private void ClearButton_OnClick(object sender, RoutedEventArgs e)
    {
        Text = string.Empty;
        Input.Clear();
        Input.Focus();
    }
}
