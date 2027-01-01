using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Project.DBC.Parser.Gui.Data;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Models;

public abstract class ModelRowViewModel : ViewModelBase, IDisposable
{
    private readonly List<INotifyPropertyChanged> _propertySources = new();
    private readonly List<INotifyCollectionChanged> _collectionSources = new();
    private bool _disposed;

    protected void Track(INotifyPropertyChanged source)
    {
        if (_propertySources.Contains(source))
            return;
        source.PropertyChanged += OnTrackedPropertyChanged;
        _propertySources.Add(source);
    }

    protected void TrackCollection(INotifyCollectionChanged source)
    {
        if (_collectionSources.Contains(source))
            return;
        source.CollectionChanged += OnTrackedCollectionChanged;
        _collectionSources.Add(source);
    }

    private void OnTrackedPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_disposed)
            OnTrackedModelChanged(sender, e.PropertyName);
    }

    private void OnTrackedCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_disposed)
            OnTrackedModelChanged(sender, null);
    }

    protected virtual void OnTrackedModelChanged(object? sender, string? propertyName) => RaiseAllProperties();

    public virtual void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        foreach (var source in _propertySources)
            source.PropertyChanged -= OnTrackedPropertyChanged;
        foreach (var source in _collectionSources)
            source.CollectionChanged -= OnTrackedCollectionChanged;
        _propertySources.Clear();
        _collectionSources.Clear();
        GC.SuppressFinalize(this);
    }
}

public sealed class ChoiceOption
{
    public string Value { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public override string ToString() => Label;
}

public sealed class GroupMessageOption
{
    public uint Id { get; init; }
    public string Label { get; init; } = string.Empty;
    public override string ToString() => Label;
}

public sealed class MessageChipViewModel
{
    public string Name { get; init; } = string.Empty;
    public string Tooltip { get; init; } = string.Empty;
}

public sealed class MenuItemViewModel
{
    public string Label { get; init; } = string.Empty;
    public string Shortcut { get; init; } = string.Empty;
    public string IconKey { get; init; } = string.Empty;
    public bool IsSeparator { get; init; }
    public bool IsEnabled { get; init; } = true;
    public Action? Action { get; init; }

    public bool HasIcon => !string.IsNullOrEmpty(IconKey);
    public bool HasShortcut => !string.IsNullOrEmpty(Shortcut);
}

public sealed class LogEntryViewModel
{
    public string Time { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public string Level { get; init; } = "info";
    public string SourcePadded => Source.PadRight(8);
    public Brush TextBrush => Level switch
    {
        "error" => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5")),
        "warning" => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCD34D")),
        _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C7D2E3"))
    };
}

public sealed class TreeRowViewModel
{
    public string Label { get; init; } = string.Empty;
    public string? Meta { get; init; }
    public string? CountText { get; init; }
    public string IconKey { get; init; } = "file";
    public Brush IconBrush { get; init; } = UiBrushes.IconGray;
    public Brush? SignalBrush { get; init; }
    public Thickness Indent { get; init; }
    public bool HasCaret { get; init; }
    public bool IsExpanded { get; init; }
    public TreeRowKind Kind { get; init; }
    public AppCategory Category { get; init; }
    public uint MessageId { get; init; }
    public string? SignalName { get; init; }
    public string Tooltip { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsExpandedState { get; init; }
    public string? SectionKey { get; init; }

    public bool HasSignalSquare => SignalBrush is not null;
    public bool HasMeta => !string.IsNullOrEmpty(Meta);
    public bool HasCount => !string.IsNullOrEmpty(CountText);
    public bool IsRootRow => Kind == TreeRowKind.NetworkRoot;
    public bool IsCategoryRow => Kind == TreeRowKind.Category;
    public bool IsLeafRow => Kind == TreeRowKind.SectionLeaf;
    public bool IsMessageRow => Kind == TreeRowKind.Message;
    public bool IsSignalRow => Kind == TreeRowKind.Signal;
    public string CaretIconKey => IsExpanded ? "chevronDown" : "chevronRight";
}

public sealed class MessageRowViewModel : ModelRowViewModel
{
    public MessageRowViewModel(MainViewModel owner, DbcMessage message)
    {
        Owner = owner;
        Message = message;
        Track(message);
        Track(message.Attributes);
        TrackCollection(message.Attributes);
    }

    public MainViewModel Owner { get; }
    public DbcMessage Message { get; }
    public string Name => Message.Name;
    public string IdHex => DbcInputValidator.FormatId(Message.Id);
    public string FrameTypeText => DbcModelHelper.MessageFrameType(Owner.Document, Message) == "extended" ? "Extended" : "Standard";
    public string DlcText => Message.Dlc.ToString(CultureInfo.InvariantCulture);
    public string SendTypeText => DbcAttributeHelper.ValueText(Owner.Document, Message.Attributes, "GenMsgSendType", Owner.ShowDefaults);
    public string CycleText => DbcAttributeHelper.ValueText(Owner.Document, Message.Attributes, "GenMsgCycleTime", Owner.ShowDefaults);
    public string Sender => Message.Sender;
    public string SignalCountText => Message.Signals.Count.ToString(CultureInfo.InvariantCulture);
    public string FrameFormatText => DbcAttributeHelper.ValueText(Owner.Document, Message.Attributes, "VFrameFormat", Owner.ShowDefaults);
    public string BrsText => DbcAttributeHelper.ValueText(Owner.Document, Message.Attributes, "CANFD_BRS", Owner.ShowDefaults);
    public string CommentText => string.IsNullOrEmpty(Message.Comment) ? "—" : Message.Comment;
    public string CommentTooltip => Message.Comment ?? string.Empty;
}

public sealed class SignalRowViewModel : ModelRowViewModel
{
    public SignalRowViewModel(MainViewModel owner, DbcMessage message, DbcSignal signal, IReadOnlyList<string> groupNames)
    {
        Owner = owner;
        Message = message;
        Signal = signal;
        GroupNames = groupNames;
        Track(message);
        Track(signal);
        Track(message.Attributes);
        Track(signal.Attributes);
        TrackCollection(message.Attributes);
        TrackCollection(signal.Attributes);
        ColorBrush = SignalColorPalette.BrushOf(owner.Document, signal);
    }

    public MainViewModel Owner { get; }
    public DbcMessage Message { get; }
    public DbcSignal Signal { get; }
    public IReadOnlyList<string> GroupNames { get; }
    public Brush ColorBrush { get; }
    public string Name => Signal.Name;
    public string MessageName => Message.Name;
    public string SignalTooltip => $"{Signal.Name} - {Signal.StartBit}|{Signal.Length}";
    public string MessageTooltip => Message.Name;
    public string StartBitText => Signal.StartBit.ToString(CultureInfo.InvariantCulture);
    public string LengthText => Signal.Length.ToString(CultureInfo.InvariantCulture);
    public string ByteOrderText => Signal.ByteOrder == DbcByteOrder.LittleEndian ? "Intel" : "Motorola";
    public string ValueTypeLabel => Signal.ValueType switch
    {
        DbcValueType.Float => "IEEE Float",
        DbcValueType.Double => "IEEE Double",
        _ => Signal.IsSigned ? "Signed" : "Unsigned"
    };

    public string MuxText => Signal.MultiplexKind switch
    {
        DbcMultiplexKind.Multiplexor => "M",
        DbcMultiplexKind.Multiplexed => $"m{Signal.MultiplexValue}",
        _ => string.Empty
    };

    public string GroupText => string.Join(", ", GroupNames);
    public bool HasMux => Signal.MultiplexKind != DbcMultiplexKind.None;
    public bool IsMuxor => Signal.MultiplexKind == DbcMultiplexKind.Multiplexor;
    public bool IsMuxed => Signal.MultiplexKind == DbcMultiplexKind.Multiplexed;
    public bool HasGroup => GroupNames.Count > 0;
    public bool HasMuxOrGroup => HasMux || HasGroup;
    public string MuxGroupTooltip => string.Join(" · ", new[] { MuxText, GroupText }.Where(s => s.Length > 0));
    public Brush MuxBackground => IsMuxor ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF6E6")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8FAF6"));
    public Brush MuxBorder => IsMuxor ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5DFB8")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C4EFE8"));
    public Brush MuxForeground => IsMuxor ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F766E"));
    public string GroupEllipsisText => GroupText;
    public bool ShowGroupOnly => !HasMux && HasGroup;

    public string InitialValueText => DbcAttributeHelper.ColumnText(Owner.Document, Signal.Attributes, "GenSigStartValue", Owner.ShowDefaults);
    public string FactorText => DbcInputValidator.FormatNumber(Signal.Factor);
    public string OffsetText => DbcInputValidator.FormatNumber(Signal.Offset);
    public string MinText => DbcInputValidator.FormatNumber(Signal.Minimum);
    public string MaxText => DbcInputValidator.FormatNumber(Signal.Maximum);
    public string UnitText => string.IsNullOrEmpty(Signal.Unit) ? "—" : Signal.Unit;
    public bool HasUnit => !string.IsNullOrEmpty(Signal.Unit);

    public string ValueTableName => DbcModelHelper.ValueTableName(Signal);
    public bool HasValueTableChip => !string.IsNullOrEmpty(ValueTableName);
    public bool ValueTableChipIsMissing => HasValueTableChip && Owner.Document.FindValueTable(ValueTableName) is null;
    public string ValueTableTooltip
    {
        get
        {
            var name = ValueTableName;
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            var table = Owner.Document.FindValueTable(name);
            return table is not null
                ? $"Value Table: {name}（{table.Values.Count} 项）"
                : $"关联的 Value Table「{name}」在数据库中未定义";
        }
    }
    public Brush ValueTableChipBackground => ValueTableChipIsMissing
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF6E6"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EAF2FF"));
    public Brush ValueTableChipBorder => ValueTableChipIsMissing
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5DFB8"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D3E2FF"));
    public Brush ValueTableChipForeground => ValueTableChipIsMissing
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D4ED8"));

    public int ValueDescCount => Signal.ValueDescriptions.Count;
    public string ValueDescTooltip => ValueDescCount > 0
        ? string.Join(", ", Signal.ValueDescriptions.Take(6).Select(v => $"{v.Key}={v.Value}"))
        : string.Empty;
    public string ValueDescriptionText => ValueDescCount > 0 ? $"VAL_ ({ValueDescCount})" : string.Empty;
    public bool HasValueDescChip => ValueDescCount > 0;
    public Brush ValueDescriptionBrush => ValueDescCount > 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0FDF4")) : UiBrushes.Transparent;
    public Brush ValueDescriptionBorder => ValueDescCount > 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C5EBD2")) : UiBrushes.Transparent;
    public Brush ValueDescriptionForeground => ValueDescCount > 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D")) : UiBrushes.Transparent;

    public string CommentText => string.IsNullOrEmpty(Signal.Comment) ? "—" : Signal.Comment;
    public string CommentTooltip => Signal.Comment ?? string.Empty;
    public string SigGroupText
    {
        get
        {
            if (GroupNames.Count > 0)
                return GroupText;
            var attr = DbcAttributeHelper.ColumnText(Owner.Document, Signal.Attributes, "SigGroup", Owner.ShowDefaults);
            return attr == "—" ? "—" : attr;
        }
    }
    public string SendTypeText => DbcAttributeHelper.ColumnText(Owner.Document, Signal.Attributes, "GenSigSendType", Owner.ShowDefaults);
    public string FuncTypeText => DbcAttributeHelper.ColumnText(Owner.Document, Signal.Attributes, "GenSigFuncType", Owner.ShowDefaults);
    public string DataIdText => DbcAttributeHelper.ColumnText(Owner.Document, Signal.Attributes, "GenSigDataID", Owner.ShowDefaults);
    public string ReceiversTooltip => Signal.Receivers.Count == 0 ? "Vector__XXX" : string.Join(", ", Signal.Receivers);
}

public sealed class NodeRowViewModel : ModelRowViewModel
{
    private readonly MainViewModel _owner;
    private readonly DbcNode _node;
    private readonly int _index;

    public NodeRowViewModel(MainViewModel owner, DbcNode node, int index)
    {
        _owner = owner;
        _node = node;
        _index = index;
        ColorBrush = SignalColorPalette.BrushAt(index);
        TxMessages = new ObservableCollection<MessageChipViewModel>();
        Track(node);
        RefreshDerived();
    }

    public MainViewModel Owner => _owner;
    public DbcNode Node => _node;
    public Brush ColorBrush { get; }
    public ObservableCollection<MessageChipViewModel> TxMessages { get; }

    public string Name
    {
        get => _node.Name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (v.Length == 0 || v == _node.Name
                || _owner.Document.Nodes.Any(n => !ReferenceEquals(n, _node) && n.Name == v))
            {
                OnPropertyChanged();
                return;
            }

            _owner.RenameNode(_node, v, inline: true);
            OnPropertyChanged();
        }
    }

    public string Comment
    {
        get => _node.Comment ?? string.Empty;
        set
        {
            if (value == (_node.Comment ?? string.Empty))
                return;
            _owner.SetNodeComment(_node, value);
        }
    }

    public int TxCount { get; private set; }
    public int RxCount { get; private set; }
    public string TxCountText => TxCount.ToString(CultureInfo.InvariantCulture);
    public string RxCountText => RxCount.ToString(CultureInfo.InvariantCulture);
    public bool HasTxMessages => TxMessages.Count > 0;
    public bool NoTxMessages => TxMessages.Count == 0;

    public void RefreshDerived()
    {
        TxMessages.Clear();
        foreach (var msg in DbcModelHelper.VisibleMessages(_owner.Document)
                     .Where(m => m.Sender == _node.Name || m.Transmitters.Contains(_node.Name)))
        {
            TxMessages.Add(new MessageChipViewModel
            {
                Name = msg.Name,
                Tooltip = DbcInputValidator.FormatId(msg.Id)
            });
        }

        TxCount = TxMessages.Count;
        RxCount = DbcModelHelper.NodeRxCount(_owner.Document, _node.Name);
        OnPropertyChanged(nameof(TxCount));
        OnPropertyChanged(nameof(RxCount));
        OnPropertyChanged(nameof(TxCountText));
        OnPropertyChanged(nameof(RxCountText));
        OnPropertyChanged(nameof(HasTxMessages));
        OnPropertyChanged(nameof(NoTxMessages));
    }
}

public sealed class EnvRowViewModel : ModelRowViewModel
{
    private readonly MainViewModel _owner;
    private readonly DbcEnvironmentVariable _env;

    public EnvRowViewModel(MainViewModel owner, DbcEnvironmentVariable env)
    {
        _owner = owner;
        _env = env;
        Track(env);
    }

    public MainViewModel Owner => _owner;
    public DbcEnvironmentVariable Environment => _env;

    public static IReadOnlyList<ChoiceOption> TypeOptions { get; } = new[]
    {
        new ChoiceOption { Value = "integer", Label = "Integer" },
        new ChoiceOption { Value = "float", Label = "Float" }
    };

    public static IReadOnlyList<ChoiceOption> AccessOptions { get; } = new[]
    {
        new ChoiceOption { Value = "DUMMY_NODE_VECTOR0", Label = "Unrestricted" },
        new ChoiceOption { Value = "DUMMY_NODE_VECTOR1", Label = "Read" },
        new ChoiceOption { Value = "DUMMY_NODE_VECTOR2", Label = "Write" },
        new ChoiceOption { Value = "DUMMY_NODE_VECTOR3", Label = "ReadWrite" }
    };

    public IReadOnlyList<ChoiceOption> TypeChoices => TypeOptions;
    public IReadOnlyList<ChoiceOption> AccessChoices => AccessOptions;

    public string Name
    {
        get => _env.Name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (v.Length == 0 || v == _env.Name
                || _owner.Document.EnvironmentVariables.Any(e => !ReferenceEquals(e, _env) && e.Name == v))
            {
                OnPropertyChanged();
                return;
            }

            _owner.RenameEnvironment(_env, v);
            OnPropertyChanged();
        }
    }

    public string Type
    {
        get => _env.Type == DbcEnvironmentVariableType.Float ? "float" : "integer";
        set
        {
            var v = value == "float" ? DbcEnvironmentVariableType.Float : DbcEnvironmentVariableType.Integer;
            if (v == _env.Type)
                return;
            _owner.SetEnvironmentType(_env, v);
            OnPropertyChanged();
        }
    }

    public string MinText
    {
        get => DbcInputValidator.FormatNumber(_env.Minimum);
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            if (Math.Abs(number - _env.Minimum) < 1e-12)
                return;
            _owner.SetEnvironmentMinimum(_env, number);
            OnPropertyChanged();
        }
    }

    public string MaxText
    {
        get => DbcInputValidator.FormatNumber(_env.Maximum);
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            if (Math.Abs(number - _env.Maximum) < 1e-12)
                return;
            _owner.SetEnvironmentMaximum(_env, number);
            OnPropertyChanged();
        }
    }

    public string Unit
    {
        get => _env.Unit;
        set
        {
            if (value == _env.Unit)
                return;
            _owner.SetEnvironmentUnit(_env, value);
        }
    }

    public string InitialText
    {
        get => DbcInputValidator.FormatNumber(_env.InitialValue);
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            if (Math.Abs(number - _env.InitialValue) < 1e-12)
                return;
            _owner.SetEnvironmentInitial(_env, number);
            OnPropertyChanged();
        }
    }

    public string Access
    {
        get => FindService.EnvironmentAccessCode(_env.Access);
        set
        {
            var access = FindService.ParseEnvironmentAccess(value);
            if (access == _env.Access)
                return;
            _owner.SetEnvironmentAccess(_env, access);
            OnPropertyChanged();
        }
    }

    public string AccessNodesText
    {
        get => string.Join(", ", _env.AccessNodes);
        set
        {
            var nodes = value.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(DbcInputValidator.SanitizeIdentifier).Where(s => s.Length > 0).Distinct().ToList();
            if (nodes.SequenceEqual(_env.AccessNodes))
                return;
            _owner.SetEnvironmentNodes(_env, nodes);
            OnPropertyChanged();
        }
    }

    public string Comment
    {
        get => _env.Comment ?? string.Empty;
        set
        {
            if (value == (_env.Comment ?? string.Empty))
                return;
            _owner.SetEnvironmentComment(_env, value);
        }
    }
}

public sealed class GroupRowViewModel : ModelRowViewModel
{
    private readonly MainViewModel _owner;
    private readonly DbcSignalGroup _group;

    private IReadOnlyList<GroupMessageOption> _messageOptions;

    public GroupRowViewModel(MainViewModel owner, DbcSignalGroup group)
    {
        _owner = owner;
        _group = group;
        _messageOptions = BuildOptions(owner.Document, group.MessageId);
        Track(group);
    }

    public MainViewModel Owner => _owner;
    public DbcSignalGroup Group => _group;
    public IReadOnlyList<GroupMessageOption> MessageOptions => _messageOptions;

    protected override void OnTrackedModelChanged(object? sender, string? propertyName)
    {
        if (propertyName == nameof(DbcSignalGroup.MessageId))
        {
            _messageOptions = BuildOptions(_owner.Document, _group.MessageId);
            OnPropertyChanged(nameof(MessageOptions));
        }

        RaiseAllProperties();
    }

    private static IReadOnlyList<GroupMessageOption> BuildOptions(DbcDocument doc, uint currentId)
    {
        var list = DbcModelHelper.VisibleMessages(doc)
            .Select(m => new GroupMessageOption { Id = m.Id, Label = $"{m.Name} · {DbcInputValidator.FormatId(m.Id)}" })
            .ToList();
        if (!list.Any(o => o.Id == currentId))
            list.Add(new GroupMessageOption { Id = currentId, Label = $"Missing · {DbcInputValidator.FormatId(currentId)}" });
        return list;
    }

    public string Name
    {
        get => _group.Name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (v.Length == 0 || v == _group.Name
                || _owner.Document.SignalGroups.Any(g => !ReferenceEquals(g, _group) && g.Name == v))
            {
                OnPropertyChanged();
                return;
            }

            _owner.RenameSignalGroup(_group, v);
            OnPropertyChanged();
        }
    }

    public uint SelectedMessageId
    {
        get => _group.MessageId;
        set
        {
            if (value == _group.MessageId)
                return;
            _owner.SetSignalGroupMessage(_group, value);
            OnPropertyChanged();
        }
    }

    public string RepetitionsText
    {
        get => _group.Repetitions.ToString(CultureInfo.InvariantCulture);
        set
        {
            var v = DbcInputValidator.ClampInt(value, 0, 9999, _group.Repetitions);
            if (v == _group.Repetitions)
            {
                OnPropertyChanged();
                return;
            }

            _owner.SetSignalGroupRepetitions(_group, v);
            OnPropertyChanged();
        }
    }

    public string SignalsText
    {
        get => string.Join(", ", _group.Signals);
        set
        {
            var signals = value.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(DbcInputValidator.SanitizeIdentifier).Where(s => s.Length > 0).Distinct().ToList();
            if (signals.SequenceEqual(_group.Signals))
                return;
            _owner.SetSignalGroupSignals(_group, signals);
            OnPropertyChanged();
        }
    }
}

public sealed class ValueTableCardViewModel : ModelRowViewModel
{
    private readonly MainViewModel _owner;
    private readonly DbcValueTable _table;

    public ValueTableCardViewModel(MainViewModel owner, DbcValueTable table)
    {
        _owner = owner;
        _table = table;
        Track(table);
        Values = new ObservableCollection<ValueTableValueRowViewModel>(
            table.Values.Select(v => new ValueTableValueRowViewModel(owner, table, v.Key)));
    }

    public MainViewModel Owner => _owner;
    public DbcValueTable Table => _table;
    public ObservableCollection<ValueTableValueRowViewModel> Values { get; }
    public string ValueCountText => $"{_table.Values.Count} values";
    public bool HasValues => Values.Count > 0;
    public bool IsEmpty => Values.Count == 0;
    public string Name
    {
        get => _table.Name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (v.Length == 0 || v == _table.Name
                || _owner.Document.ValueTables.Any(t => !ReferenceEquals(t, _table) && t.Name == v))
            {
                OnPropertyChanged();
                return;
            }

            _owner.RenameValueTable(_table, v, inline: true);
            OnPropertyChanged();
        }
    }
}

public sealed class ValueTableValueRowViewModel : ViewModelBase
{
    private readonly MainViewModel _owner;
    private readonly DbcValueTable _table;
    private long _key;

    public ValueTableValueRowViewModel(MainViewModel owner, DbcValueTable table, long key)
    {
        _owner = owner;
        _table = table;
        _key = key;
    }

    public MainViewModel Owner => _owner;
    public DbcValueTable Table => _table;
    public long Key => _key;

    public string ValueText
    {
        get => _key.ToString(CultureInfo.InvariantCulture);
        set
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var next))
            {
                OnPropertyChanged();
                return;
            }

            if (next == _key)
                return;
            if (_table.Values.ContainsKey(next))
            {
                OnPropertyChanged();
                return;
            }

            _owner.SetValueTableValue(_table, _key, next, inline: true);
            _key = next;
            OnPropertyChanged();
        }
    }

    public string Label
    {
        get => _table.Values.TryGetValue(_key, out var label) ? label : string.Empty;
        set
        {
            if (_table.Values.TryGetValue(_key, out var old) && old == value)
                return;
            _owner.SetValueTableLabel(_table, _key, value);
        }
    }
}

public sealed class AttrDefRowViewModel : ModelRowViewModel
{
    private readonly MainViewModel _owner;
    private readonly DbcAttributeDefinition _definition;

    public AttrDefRowViewModel(MainViewModel owner, DbcAttributeDefinition definition)
    {
        _owner = owner;
        _definition = definition;
        Track(definition);
    }

    public MainViewModel Owner => _owner;
    public DbcAttributeDefinition Definition => _definition;

    public static IReadOnlyList<string> ObjectTypes { get; } = new[] { "Network", "Node", "Message", "Signal", "Env" };
    public static IReadOnlyList<string> ValueTypes { get; } = new[] { "STRING", "INT", "FLOAT", "HEX", "ENUM" };
    public IReadOnlyList<string> ObjectTypeChoices => ObjectTypes;
    public IReadOnlyList<string> ValueTypeChoices => ValueTypes;

    public string Name
    {
        get => _definition.Name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (v.Length == 0 || v == _definition.Name
                || _owner.Document.AttributeDefinitions.Any(d =>
                    !ReferenceEquals(d, _definition) && string.Equals(d.Name, v, StringComparison.OrdinalIgnoreCase)))
            {
                OnPropertyChanged();
                return;
            }

            _owner.RenameAttributeDefinition(_definition, v, inline: true);
            OnPropertyChanged();
        }
    }

    public string ObjectType
    {
        get => DbcAttributeHelper.ObjectTypeToken(_definition.ObjectType);
        set
        {
            var parsed = DbcAttributeHelper.ParseObjectType(value);
            if (parsed == _definition.ObjectType)
                return;
            _owner.SetAttributeDefinitionObjectType(_definition, parsed, inline: true);
            OnPropertyChanged();
        }
    }

    public string ValueType
    {
        get => DbcAttributeHelper.ValueTypeToken(_definition.ValueType);
        set
        {
            var parsed = DbcAttributeHelper.ParseValueType(value);
            if (parsed == _definition.ValueType)
                return;
            _owner.SetAttributeDefinitionValueType(_definition, parsed, inline: true);
            OnPropertyChanged();
            OnPropertyChanged(nameof(MinText));
            OnPropertyChanged(nameof(MaxText));
            OnPropertyChanged(nameof(EnumValuesText));
        }
    }

    public string MinText
    {
        get => _definition.Minimum is null ? string.Empty : DbcInputValidator.FormatNumber(_definition.Minimum);
        set
        {
            double? next = null;
            if (!string.IsNullOrWhiteSpace(value))
            {
                if (!DbcInputValidator.TryParseDouble(value, out var number))
                {
                    OnPropertyChanged();
                    return;
                }

                next = number;
            }

            if (_definition.Minimum == next)
                return;
            _owner.SetAttributeDefinitionMinimum(_definition, next, inline: true);
            OnPropertyChanged();
        }
    }

    public string MaxText
    {
        get => _definition.Maximum is null ? string.Empty : DbcInputValidator.FormatNumber(_definition.Maximum);
        set
        {
            double? next = null;
            if (!string.IsNullOrWhiteSpace(value))
            {
                if (!DbcInputValidator.TryParseDouble(value, out var number))
                {
                    OnPropertyChanged();
                    return;
                }

                next = number;
            }

            if (_definition.Maximum == next)
                return;
            _owner.SetAttributeDefinitionMaximum(_definition, next, inline: true);
            OnPropertyChanged();
        }
    }

    public string EnumValuesText
    {
        get => string.Join(", ", _definition.EnumValues);
        set
        {
            var list = value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            if (list.SequenceEqual(_definition.EnumValues))
                return;
            _owner.SetAttributeDefinitionEnumValues(_definition, list, inline: true);
            OnPropertyChanged();
        }
    }

    public string DefaultText
    {
        get => _definition.DefaultValue ?? string.Empty;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (_definition.DefaultValue == next)
                return;
            _owner.SetAttributeDefinitionDefault(_definition, next, inline: true);
            OnPropertyChanged();
        }
    }
}

public sealed class AttributeRowViewModel : ViewModelBase
{
    private readonly AttributeTableViewModel _table;
    private readonly DbcAttributeDefinition _definition;
    private readonly DbcAttributeCollection _attributes;
    private readonly string _scope;
    private string _valueText;

    public AttributeRowViewModel(AttributeTableViewModel table, DbcAttributeDefinition definition)
    {
        _table = table;
        _definition = definition;
        _attributes = table.Attributes;
        _scope = table.Scope;
        _valueText = DbcAttributeHelper.GetInfo(table.Main.Document, _attributes, definition).Value;
        EnumOptions = BuildEnumOptions();
    }

    public string Name => _definition.Name;
    public string ValueTypeText => DbcAttributeHelper.ValueTypeToken(_definition.ValueType);
    public bool IsEnum => _definition.ValueType == DbcAttributeValueType.Enum;
    public bool IsNumber => _definition.ValueType is DbcAttributeValueType.Integer or DbcAttributeValueType.Float or DbcAttributeValueType.Hex;
    public IReadOnlyList<string> EnumOptions { get; }

    private IReadOnlyList<string> BuildEnumOptions()
    {
        var values = _definition.EnumValues.Count > 0
            ? _definition.EnumValues.ToList()
            : new List<string> { _valueText };
        if (!string.IsNullOrEmpty(_valueText) && !values.Contains(_valueText))
            values.Add(_valueText);
        return values;
    }

    public string ValueText
    {
        get => _valueText;
        set
        {
            if (value == _valueText)
                return;
            if (!_table.Main.SetAttribute(_attributes, _definition, value, _scope))
            {
                OnPropertyChanged();
                return;
            }

            _valueText = DbcAttributeHelper.GetInfo(_table.Main.Document, _attributes, _definition).Value;
            OnPropertyChanged();
            RefreshState();
        }
    }

    public bool IsExplicit => _attributes.TryGet(_definition.Name, out _);
    public bool IsDefault => !IsExplicit;
    public string DefaultText
    {
        get
        {
            var def = _definition.DefaultValue;
            if (string.IsNullOrEmpty(def))
                return "—";
            return DbcAttributeHelper.DefaultText(_definition) + (_table.Main.ShowDefaults ? " *" : string.Empty);
        }
    }
    public string StatusDefaultText => _table.Main.ShowDefaults ? "Default *" : "Default";

    public void Reset()
    {
        _table.Main.ResetAttribute(_attributes, _definition, _scope);
        _valueText = DbcAttributeHelper.GetInfo(_table.Main.Document, _attributes, _definition).Value;
        OnPropertyChanged(nameof(ValueText));
        RefreshState();
    }

    public void RefreshState()
    {
        OnPropertyChanged(nameof(IsExplicit));
        OnPropertyChanged(nameof(IsDefault));
        OnPropertyChanged(nameof(DefaultText));
        OnPropertyChanged(nameof(StatusDefaultText));
    }
}

public sealed class AttributeTableViewModel : ViewModelBase
{
    public AttributeTableViewModel(MainViewModel main, DbcDocument doc, DbcAttributeObjectType objectType, DbcAttributeCollection attributes, string scope, string title)
    {
        Main = main;
        Document = doc;
        ObjectType = objectType;
        Attributes = attributes;
        Scope = scope;
        Title = title;
        Rows = new ObservableCollection<AttributeRowViewModel>();
        Rebuild();
    }

    public MainViewModel Main { get; }
    public DbcDocument Document { get; }
    public DbcAttributeObjectType ObjectType { get; }
    public DbcAttributeCollection Attributes { get; }
    public string Scope { get; }
    public string Title { get; }
    public ObservableCollection<AttributeRowViewModel> Rows { get; }
    public bool HasRows => Rows.Count > 0;
    public bool IsEmpty => Rows.Count == 0;
    public string EmptyText => "No attribute definitions for this object type. Create one in Database → Attribute Definitions.";

    public void Rebuild()
    {
        Rows.Clear();
        foreach (var def in Document.AttributeDefinitions.Where(d => d.ObjectType == ObjectType))
            Rows.Add(new AttributeRowViewModel(this, def));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(IsEmpty));
    }

    public void RefreshStates()
    {
        foreach (var row in Rows)
            row.RefreshState();
    }
}
