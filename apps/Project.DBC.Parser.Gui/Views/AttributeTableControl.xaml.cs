using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels;

namespace Project.DBC.Parser.Gui.Views;

public partial class AttributeTableControl : UserControl
{
    public static readonly DependencyProperty TableProperty = DependencyProperty.Register(
        nameof(Table),
        typeof(AttributeTableViewModel),
        typeof(AttributeTableControl),
        new PropertyMetadata(null, OnTableChanged));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(AttributeTableControl),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(AttributeTableControl),
        new PropertyMetadata("No attribute definitions for this object type. Create one in Database → Attribute Definitions."));

    private AttributeTableViewModel? _subscribed;

    public AttributeTableControl()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateState();
    }

    public AttributeTableViewModel? Table
    {
        get => (AttributeTableViewModel?)GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    private static void OnTableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((AttributeTableControl)d).UpdateState();

    private void UpdateState()
    {
        if (_subscribed is not null)
            _subscribed.PropertyChanged -= OnTablePropertyChanged;
        _subscribed = Table;
        if (_subscribed is not null)
            _subscribed.PropertyChanged += OnTablePropertyChanged;

        var hasRows = Table is { HasRows: true };
        if (RowsGrid is not null)
            RowsGrid.Visibility = hasRows ? Visibility.Visible : Visibility.Collapsed;
        if (EmptyLabel is not null)
        {
            EmptyLabel.Visibility = hasRows ? Visibility.Collapsed : Visibility.Visible;
            EmptyLabel.Text = Table is null ? EmptyText : Table.EmptyText;
        }
    }

    private void OnTablePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AttributeTableViewModel.HasRows) or nameof(AttributeTableViewModel.IsEmpty))
            UpdateState();
    }

    private void ResetButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Models.AttributeRowViewModel row })
            row.Reset();
    }
}
