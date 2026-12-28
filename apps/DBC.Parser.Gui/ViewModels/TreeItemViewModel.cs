using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media;

namespace DBC.Parser.Gui.ViewModels;

public sealed class TreeItemViewModel : ViewModelBase
{
    private static readonly Brush DocBrush = CreateBrush("#2563EB");
    private static readonly Brush NodeBrush = CreateBrush("#0EA5A4");
    private static readonly Brush MessageBrush = CreateBrush("#4F46E5");
    private static readonly Brush SignalBrush = CreateBrush("#8B5CF6");
    private static readonly Brush TableBrush = CreateBrush("#F59E0B");
    private static readonly Brush EnvironmentBrush = CreateBrush("#10B981");
    private static readonly Brush AttributeBrush = CreateBrush("#64748B");
    private static readonly Brush GroupBrush = CreateBrush("#EC4899");

    private readonly string? _staticHeader;
    private readonly object _payload;
    private bool _isExpanded;
    private bool _isSelected;
    private bool _isVisible = true;

    public TreeItemViewModel(string header, object payload, bool isExpanded = false)
    {
        _staticHeader = header;
        _payload = payload;
        _isExpanded = isExpanded;

        (Badge, Glyph, IconBrush) = Describe(payload);

        if (payload is INotifyPropertyChanged notifier)
            notifier.PropertyChanged += OnPayloadPropertyChanged;
    }

    public object Payload => _payload;

    public ObservableCollection<TreeItemViewModel> Children { get; } = new();

    public string Badge { get; }

    public string Glyph { get; }

    public Brush IconBrush { get; }

    public string Header => _payload switch
    {
        NodeViewModel node => node.DisplayName,
        MessageViewModel message => message.DisplayName,
        SignalViewModel signal => signal.DisplayName,
        ValueTableViewModel table => table.DisplayName,
        EnvironmentVariableViewModel environment => environment.DisplayName,
        AttributeDefinitionViewModel definition => definition.DisplayName,
        SignalGroupViewModel group => group.DisplayName,
        _ => _staticHeader ?? string.Empty
    };

    public bool IsExpanded
    {
        get => _isExpanded;
        set => Set(ref _isExpanded, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        private set => Set(ref _isVisible, value);
    }

    public bool ApplyFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            IsVisible = true;
            foreach (var child in Children)
                child.ApplyFilter(null);
            return true;
        }

        var selfMatch = Header.Contains(filter, StringComparison.OrdinalIgnoreCase);
        var childMatch = false;
        foreach (var child in Children)
            childMatch |= child.ApplyFilter(filter);

        IsVisible = selfMatch || childMatch;
        if (childMatch)
            IsExpanded = true;

        return IsVisible;
    }

    private static (string Badge, string Glyph, Brush Brush) Describe(object payload) => payload switch
    {
        DocumentViewModel => ("D", "\uE774", DocBrush),
        DocumentContextViewModel => ("D", "\uE774", DocBrush),
        NodeViewModel => ("N", "\uE716", NodeBrush),
        NodePageViewModel => ("N", "\uE716", NodeBrush),
        MessageViewModel => ("M", "\uE715", MessageBrush),
        MessagePageViewModel => ("M", "\uE715", MessageBrush),
        SignalViewModel => ("S", "\uE9D9", SignalBrush),
        AllSignalsContextViewModel => ("S", "\uE9D9", SignalBrush),
        MessageSignalContextViewModel => ("S", "\uE9D9", SignalBrush),
        ValueTableViewModel => ("V", "\uE8EF", TableBrush),
        ValueTablePageViewModel => ("V", "\uE8EF", TableBrush),
        EnvironmentVariableViewModel => ("E", "\uE8EF", EnvironmentBrush),
        EnvironmentPageViewModel => ("E", "\uE8EF", EnvironmentBrush),
        AttributeDefinitionViewModel => ("A", "\uE713", AttributeBrush),
        AttributeDefinitionPageViewModel => ("A", "\uE713", AttributeBrush),
        AttributeListViewModel => ("A", "\uE8EC", AttributeBrush),
        SignalGroupViewModel => ("G", "\uE8EF", GroupBrush),
        SignalGroupPageViewModel => ("G", "\uE8EF", GroupBrush),
        _ => ("•", "\uE8EF", AttributeBrush)
    };

    private static Brush CreateBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    private void OnPayloadPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "DisplayName")
            OnPropertyChanged(nameof(Header));
    }
}
