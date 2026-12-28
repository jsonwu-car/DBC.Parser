using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DBC.Parser.Gui.Controls;

public partial class SearchBox : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(SearchBox),
        new FrameworkPropertyMetadata(
            string.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnTextPropertyChanged));

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(SearchBox),
        new PropertyMetadata("搜索…"));

    public static readonly DependencyProperty IsDarkProperty = DependencyProperty.Register(
        nameof(IsDark),
        typeof(bool),
        typeof(SearchBox),
        new PropertyMetadata(false, OnIsDarkChanged));

    public SearchBox()
    {
        InitializeComponent();
        ApplyVariant();
        UpdateVisualState();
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

    public bool IsDark
    {
        get => (bool)GetValue(IsDarkProperty);
        set => SetValue(IsDarkProperty, value);
    }

    private static void OnIsDarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SearchBox)d).ApplyVariant();

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SearchBox)d).UpdateVisualState();

    private void ApplyVariant()
    {
        if (Box == null)
            return;

        if (IsDark)
        {
            Box.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#16233A"));
            Box.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#27364F"));
            Input.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            Input.CaretBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#93C5FD"));
            PlaceholderText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7C8DA6"));
            SearchGlyph.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7C8DA6"));
            ClearButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
        }
        else
        {
            Box.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F5F9"));
            Box.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            Input.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
            Input.CaretBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB"));
            PlaceholderText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            SearchGlyph.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            ClearButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6"));
        }
    }

    private void UpdateVisualState(string? value = null)
    {
        if (PlaceholderText == null || ClearButton == null)
            return;

        var isEmpty = string.IsNullOrEmpty(value ?? Text);
        PlaceholderText.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        ClearButton.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Input_OnTextChanged(object sender, TextChangedEventArgs e) => UpdateVisualState(Input.Text);

    private void Input_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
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
