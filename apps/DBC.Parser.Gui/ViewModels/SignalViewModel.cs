using System.ComponentModel;
using System.Windows.Media;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class SignalViewModel : ViewModelBase
{
    private readonly DbcSignal _model;
    private Brush _accentBrush = Brushes.SteelBlue;
    private MessageViewModel? _ownerMessage;
    private bool _isSelected;

    public SignalViewModel(DbcSignal model)
    {
        _model = model;
        Receivers = new StringListViewModel("接收节点", model.Receivers);
        ValueDescriptions = new LongTextMapViewModel("值描述 (VAL_)", model.ValueDescriptions);
        Attributes = new AttributeListViewModel("信号属性 (BA_)", model.Attributes);

        Receivers.Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ReceiverSummary));
        Attributes.Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(AttributeCount));
    }

    public DbcSignal Model => _model;

    public MessageViewModel? OwnerMessage
    {
        get => _ownerMessage;
        internal set
        {
            var previous = _ownerMessage;
            if (!Set(ref _ownerMessage, value))
                return;

            if (previous != null)
                previous.PropertyChanged -= OnOwnerPropertyChanged;
            if (value != null)
                value.PropertyChanged += OnOwnerPropertyChanged;

            OnPropertyChanged(nameof(MessageName));
            OnPropertyChanged(nameof(MessageIdHex));
            OnPropertyChanged(nameof(MessageDisplay));
            OnPropertyChanged(nameof(SenderDisplay));
            OnPropertyChanged(nameof(GroupSummary));
        }
    }

    public string MessageName => _ownerMessage?.Name ?? "—";

    public string MessageIdHex => _ownerMessage?.IdHex ?? string.Empty;

    public string MessageDisplay => _ownerMessage == null
        ? "—"
        : $"{_ownerMessage.Name} · {_ownerMessage.IdHex}";

    public string SenderDisplay => _ownerMessage?.Sender ?? "—";

    public string GroupSummary
    {
        get
        {
            var document = _ownerMessage?.Document;
            var owner = _ownerMessage;
            if (document == null || owner == null)
                return "—";

            var names = document.SignalGroups
                .Where(group => group.MessageId == owner.Id && group.Signals.Items.Contains(Name))
                .Select(group => group.Name)
                .ToList();

            return names.Count == 0 ? "—" : string.Join(", ", names);
        }
    }

    public string MultiplexDisplay => _model.MultiplexKind switch
    {
        DbcMultiplexKind.Multiplexor => "M · 复用器",
        DbcMultiplexKind.Multiplexed => $"m{_model.MultiplexValue} · 被复用",
        _ => "—"
    };

    public string ReceiverSummary =>
        Receivers.Items.Count == 0 ? "—" : string.Join(", ", Receivers.Items);

    public int AttributeCount => Attributes.Count;

    public string ValueTypeDisplay => _model.ValueType switch
    {
        DbcValueType.Float => "float32",
        DbcValueType.Double => "float64",
        _ => "integer"
    };

    public string BitRangeDisplay => $"{StartBit} … {StartBit + Math.Max(0, Length) - 1}";

    public void RefreshDerivedProperties()
    {
        OnPropertyChanged(nameof(MessageDisplay));
        OnPropertyChanged(nameof(SenderDisplay));
        OnPropertyChanged(nameof(GroupSummary));
        OnPropertyChanged(nameof(MultiplexDisplay));
        OnPropertyChanged(nameof(ReceiverSummary));
        OnPropertyChanged(nameof(AttributeCount));
        OnPropertyChanged(nameof(ValueTypeDisplay));
        OnPropertyChanged(nameof(BitRangeDisplay));
    }

    public Brush AccentBrush
    {
        get => _accentBrush;
        internal set => Set(ref _accentBrush, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        internal set => Set(ref _isSelected, value);
    }

    public string DisplayName => $"信号: {Name} [{StartBit}|{Length}]";

    public string LayoutSummary => $"{ByteOrder switch { DbcByteOrder.BigEndian => "Motorola", _ => "Intel" }} · {Length} bit @ {StartBit}";

    public string LayoutSummaryShort => $"{Length}b@{StartBit}";

    public string ByteOrderShort => _model.ByteOrder == DbcByteOrder.BigEndian ? "Motorola" : "Intel";

    public string MultiplexShort => _model.MultiplexKind switch
    {
        DbcMultiplexKind.Multiplexor => "M",
        DbcMultiplexKind.Multiplexed => $"m{_model.MultiplexValue}",
        _ => string.Empty
    };

    public string RangeSummary => $"{Minimum:G} … {Maximum:G} {Unit}".TrimEnd();

    public string Name
    {
        get => _model.Name;
        set
        {
            if (_model.Name == value)
                return;
            _model.Name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(GroupSummary));
        }
    }

    public int StartBit
    {
        get => _model.StartBit;
        set
        {
            if (_model.StartBit == value)
                return;
            _model.StartBit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(LayoutSummary));
            OnPropertyChanged(nameof(LayoutSummaryShort));
            OnPropertyChanged(nameof(BitRangeDisplay));
        }
    }

    public int Length
    {
        get => _model.Length;
        set
        {
            if (_model.Length == value)
                return;
            _model.Length = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(LayoutSummary));
            OnPropertyChanged(nameof(LayoutSummaryShort));
            OnPropertyChanged(nameof(BitRangeDisplay));
        }
    }

    public DbcByteOrder ByteOrder
    {
        get => _model.ByteOrder;
        set
        {
            if (_model.ByteOrder == value)
                return;
            _model.ByteOrder = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LayoutSummary));
            OnPropertyChanged(nameof(ByteOrderShort));
        }
    }

    public bool IsSigned
    {
        get => _model.IsSigned;
        set
        {
            if (_model.IsSigned == value)
                return;
            _model.IsSigned = value;
            OnPropertyChanged();
        }
    }

    public double Factor
    {
        get => _model.Factor;
        set
        {
            if (_model.Factor.Equals(value))
                return;
            _model.Factor = value;
            OnPropertyChanged();
        }
    }

    public double Offset
    {
        get => _model.Offset;
        set
        {
            if (_model.Offset.Equals(value))
                return;
            _model.Offset = value;
            OnPropertyChanged();
        }
    }

    public double Minimum
    {
        get => _model.Minimum;
        set
        {
            if (_model.Minimum.Equals(value))
                return;
            _model.Minimum = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RangeSummary));
        }
    }

    public double Maximum
    {
        get => _model.Maximum;
        set
        {
            if (_model.Maximum.Equals(value))
                return;
            _model.Maximum = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RangeSummary));
        }
    }

    public string Unit
    {
        get => _model.Unit;
        set
        {
            if (_model.Unit == value)
                return;
            _model.Unit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RangeSummary));
        }
    }

    public string Comment
    {
        get => _model.Comment ?? string.Empty;
        set
        {
            var comment = value.Length == 0 ? null : value;
            if (_model.Comment == comment)
                return;
            _model.Comment = comment;
            OnPropertyChanged();
        }
    }

    public DbcMultiplexKind MultiplexKind
    {
        get => _model.MultiplexKind;
        set
        {
            if (_model.MultiplexKind == value)
                return;
            _model.MultiplexKind = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanEditMultiplexValue));
            OnPropertyChanged(nameof(MultiplexShort));
            OnPropertyChanged(nameof(MultiplexDisplay));
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    public int MultiplexValue
    {
        get => _model.MultiplexValue;
        set
        {
            if (_model.MultiplexValue == value)
                return;
            _model.MultiplexValue = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(MultiplexShort));
            OnPropertyChanged(nameof(MultiplexDisplay));
        }
    }

    public bool CanEditMultiplexValue => _model.MultiplexKind == DbcMultiplexKind.Multiplexed;

    public DbcValueType ValueType
    {
        get => _model.ValueType;
        set
        {
            if (_model.ValueType == value)
                return;
            _model.ValueType = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ValueTypeDisplay));
        }
    }

    public StringListViewModel Receivers { get; }

    public LongTextMapViewModel ValueDescriptions { get; }

    public AttributeListViewModel Attributes { get; }

    private void OnOwnerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MessageViewModel.Name))
        {
            OnPropertyChanged(nameof(MessageName));
            OnPropertyChanged(nameof(MessageDisplay));
        }
        else if (e.PropertyName is nameof(MessageViewModel.Id) or nameof(MessageViewModel.IdHex))
        {
            OnPropertyChanged(nameof(MessageIdHex));
            OnPropertyChanged(nameof(MessageDisplay));
            OnPropertyChanged(nameof(GroupSummary));
        }
        else if (e.PropertyName == nameof(MessageViewModel.Sender))
        {
            OnPropertyChanged(nameof(SenderDisplay));
        }
    }
}
