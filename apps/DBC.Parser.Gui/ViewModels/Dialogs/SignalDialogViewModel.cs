using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.Comm;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;
using DBC.Parser.Parsing;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public sealed class ValueDescRowViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly DbcMessage _message;
    private readonly DbcSignal _signal;
    private long _key;

    public ValueDescRowViewModel(MainViewModel main, DbcMessage message, DbcSignal signal, long key)
    {
        _main = main;
        _message = message;
        _signal = signal;
        _key = key;
        RemoveCommand = new RelayCommand(() => _main.RemoveValueDescription(_message, _signal, _key));
    }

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
            if (_main.SetValueDescriptionValue(_message, _signal, _key, next))
                _key = next;
            OnPropertyChanged();
        }
    }

    public string Label
    {
        get => _signal.ValueDescriptions.TryGetValue(_key, out var label) ? label : string.Empty;
        set
        {
            if (_signal.ValueDescriptions.TryGetValue(_key, out var old) && old == value)
                return;
            _main.SetValueDescriptionLabel(_message, _signal, _key, value);
        }
    }

    public ICommand RemoveCommand { get; }
}

public sealed class NodeCheckViewModel : ViewModelBase
{
    public string NodeName { get; init; } = string.Empty;
    public bool IsOn { get; init; }
    public bool IsExtra { get; init; }
    public ICommand ToggleCommand { get; init; } = null!;
}

public sealed class SignalDialogViewModel : DialogViewModelBase
{
    private uint _messageId;
    private string _signalName;
    private AttributeTableViewModel? _signalAttributes;
    private DbcSignal? _optionalAttributesTarget;
    private NodeCheckViewModel? _lastNodeCheck;

    public SignalDialogViewModel(MainViewModel main, uint messageId, string signalName) : base(main)
    {
        _messageId = messageId;
        _signalName = signalName;
        AddValueDescCommand = new RelayCommand(AddValueDesc, () => Signal is not null);
        CreateValueTableCommand = new RelayCommand(CreateValueTable, () => Signal is not null);
        ImportValueTableCommand = new RelayCommand(ImportValueTable, () => CanImportValueTable);
        RebuildAll();
    }

    public override DialogKind Kind => DialogKind.Signal;
    public override string IconKey => "signal";
    public override double Width => 880;
    public override double Height => 600;
    public override bool IsTargetValid => Message is not null && Signal is not null;

    public DbcMessage? Message => Main.Document.FindMessage(_messageId);
    public DbcSignal? Signal => Message?.FindSignal(_signalName);

    public override string Title
    {
        get
        {
            var sig = Signal;
            return sig is null ? "Signal" : $"Signal - {sig.Name}";
        }
    }

    public int TabIndex
    {
        get => Main.SigTabIndex;
        set => Main.SigTabIndex = value;
    }

    public ObservableCollection<ValueDescRowViewModel> ValueDescriptions { get; } = new();
    public ObservableCollection<NodeCheckViewModel> ReceiverOptions { get; } = new();
    public ObservableCollection<string> LinkedValueTableChips { get; } = new();
    public IReadOnlyList<string> DisplayFormatOptions
    {
        get
        {
            var def = DbcAttributeHelper.FindDefinition(Main.Document, "DisplayFormat");
            if (def is not null && def.EnumValues.Count > 0)
                return def.EnumValues.ToList();
            return new[] { "Dec", "Hex", "Bin" };
        }
    }

    public IReadOnlyList<ChoiceOption> ValueTableOptions
    {
        get
        {
            var list = new List<ChoiceOption> { new() { Value = string.Empty, Label = "— None —" } };
            var current = DbcModelHelper.ValueTableName(Signal ?? new DbcSignal("x"));
            foreach (var table in Main.Document.ValueTables)
                list.Add(new ChoiceOption { Value = table.Name, Label = $"{table.Name} ({table.Values.Count})" });
            if (!string.IsNullOrEmpty(current) && !Main.Document.ValueTables.Any(t => t.Name == current))
                list.Add(new ChoiceOption { Value = current, Label = $"{current}（未定义）" });
            return list;
        }
    }

    public string Name
    {
        get => Signal?.Name ?? string.Empty;
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            Main.SetSignalName(msg, sig, value, "ds.name");
            OnPropertyChanged();
        }
    }

    public string MessageSummary => Message is null ? string.Empty : $"{Message.Name} · {DbcInputValidator.FormatId(Message.Id)}";

    public string StartBitText
    {
        get => (Signal?.StartBit ?? 0).ToString(CultureInfo.InvariantCulture);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                Main.SetSignalStartBit(msg, sig, number, "ds.startBit");
            OnPropertyChanged();
        }
    }

    public string LengthText
    {
        get => (Signal?.Length ?? 0).ToString(CultureInfo.InvariantCulture);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                Main.SetSignalLength(msg, sig, number, "ds.length");
            OnPropertyChanged();
        }
    }

    public string ByteOrder
    {
        get => Signal?.ByteOrder == DbcByteOrder.BigEndian ? "motorola" : "intel";
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            var order = value == "motorola" ? DbcByteOrder.BigEndian : DbcByteOrder.LittleEndian;
            Main.SetSignalByteOrder(msg, sig, order, "ds.byteOrder");
            OnPropertyChanged();
        }
    }

    public string ValueType
    {
        get
        {
            var sig = Signal;
            if (sig is null)
                return "unsigned";
            if (sig.ValueType == DbcValueType.Float)
                return "float";
            if (sig.ValueType == DbcValueType.Double)
                return "double";
            return sig.IsSigned ? "signed" : "unsigned";
        }
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            var kind = value switch
            {
                "signed" => SignalValueKind.Signed,
                "float" => SignalValueKind.Float,
                "double" => SignalValueKind.Double,
                _ => SignalValueKind.Unsigned
            };
            Main.SetSignalValueKind(msg, sig, kind, "ds.valueType");
            OnPropertyChanged();
        }
    }

    public string Multiplex
    {
        get => Signal?.MultiplexKind switch
        {
            DbcMultiplexKind.Multiplexor => "mux",
            DbcMultiplexKind.Multiplexed => "muxed",
            _ => "none"
        };
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            Main.SetSignalMultiplex(msg, sig, value, "ds.multiplex");
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowMuxValue));
        }
    }

    public bool ShowMuxValue => Signal?.MultiplexKind == DbcMultiplexKind.Multiplexed;

    public string MuxValueText
    {
        get => (Signal?.MultiplexValue ?? 0).ToString(CultureInfo.InvariantCulture);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                Main.SetSignalMuxValue(msg, sig, number, "ds.muxValue");
            OnPropertyChanged();
        }
    }

    public string DbcStatementText
    {
        get
        {
            var sig = Signal;
            if (sig is null)
                return string.Empty;
            var order = sig.ByteOrder == DbcByteOrder.LittleEndian ? "1" : "0";
            var sign = sig.IsSigned ? "-" : "+";
            return $"SG_ {sig.Name} : {sig.StartBit}|{sig.Length}@{order}{sign}";
        }
    }

    public bool HasWarning
    {
        get
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return false;
            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            return layout.ConflictMap.ContainsKey(sig.Name) || layout.OutOfRange.ContainsKey(sig.Name);
        }
    }

    public bool WarningIsDanger
    {
        get
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return false;
            return BitLayoutHelper.AnalyzeLayout(msg).ConflictMap.ContainsKey(sig.Name);
        }
    }

    public bool ShowDangerWarning => HasWarning && WarningIsDanger;
    public bool ShowWarnWarning => HasWarning && !WarningIsDanger;

    public string WarningText
    {
        get
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return string.Empty;
            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            var conflict = layout.ConflictMap.TryGetValue(sig.Name, out var items) ? items : null;
            var outBits = layout.OutOfRange.TryGetValue(sig.Name, out var bits) ? bits : null;
            var parts = new List<string>();
            if (conflict is not null)
            {
                parts.Add($"Signal overlaps with {string.Join(", ", conflict.Select(c => $"{c.Other} ({BitLayoutHelper.FormatBitRanges(c.Bits)})"))}.");
            }

            if (outBits is not null)
                parts.Add($"{outBits.Count} bit(s) outside DLC {msg.Dlc}.");
            return string.Join(" ", parts);
        }
    }

    public string FactorText
    {
        get => Signal is null ? string.Empty : DbcInputValidator.FormatNumber(Signal.Factor);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (DbcInputValidator.TryParseDouble(value, out var number))
                Main.SetSignalFactor(msg, sig, number, "ds.factor");
            OnPropertyChanged();
        }
    }

    public string OffsetText
    {
        get => Signal is null ? string.Empty : DbcInputValidator.FormatNumber(Signal.Offset);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (DbcInputValidator.TryParseDouble(value, out var number))
                Main.SetSignalOffset(msg, sig, number, "ds.offset");
            OnPropertyChanged();
        }
    }

    public string MinText
    {
        get => Signal is null ? string.Empty : DbcInputValidator.FormatNumber(Signal.Minimum);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (DbcInputValidator.TryParseDouble(value, out var number))
                Main.SetSignalMin(msg, sig, number, "ds.min");
            OnPropertyChanged();
        }
    }

    public string MaxText
    {
        get => Signal is null ? string.Empty : DbcInputValidator.FormatNumber(Signal.Maximum);
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            if (DbcInputValidator.TryParseDouble(value, out var number))
                Main.SetSignalMax(msg, sig, number, "ds.max");
            OnPropertyChanged();
        }
    }

    public string UnitText
    {
        get => Signal?.Unit ?? string.Empty;
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            Main.SetSignalUnit(msg, sig, value, "ds.unit");
        }
    }

    public string InitialValueText
    {
        get => Signal is null ? string.Empty : DbcAttributeHelper.GetRaw(Main.Document, Signal.Attributes, "GenSigStartValue");
        set
        {
            var sig = Signal;
            if (sig is null)
                return;
            var def = DbcAttributeHelper.FindDefinition(Main.Document, "GenSigStartValue");
            if (def is null)
                return;
            Main.SetAttribute(sig.Attributes, def, value, "signal");
            OnPropertyChanged();
        }
    }

    public string DisplayFormatSelected
    {
        get => Signal is null ? "Dec" : DbcAttributeHelper.GetInfo(Main.Document, Signal.Attributes, "DisplayFormat").Value;
        set
        {
            var sig = Signal;
            if (sig is null)
                return;
            var def = DbcAttributeHelper.FindDefinition(Main.Document, "DisplayFormat");
            if (def is null)
                return;
            Main.SetAttribute(sig.Attributes, def, value, "signal");
            OnPropertyChanged();
        }
    }

    public string ValueTableSelected
    {
        get => Signal is null ? string.Empty : DbcModelHelper.ValueTableName(Signal);
        set
        {
            var sig = Signal;
            if (sig is null)
                return;
            var def = DbcAttributeHelper.FindDefinition(Main.Document, "ValueTable");
            if (def is not null)
            {
                Main.SetAttribute(sig.Attributes, def, value, "signal");
            }
            else if (string.IsNullOrEmpty(value))
            {
                if (!sig.Attributes.TryGet("ValueTable", out _))
                    return;
                Main.PushUndo();
                sig.Attributes.Remove("ValueTable");
                Main.NotifyDocumentMutated(MutationKind.Field);
            }
            else
            {
                Main.PushUndo();
                sig.Attributes.Set("ValueTable", value, isQuoted: true);
                Main.NotifyDocumentMutated(MutationKind.Field);
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(ValueTableOptions));
        }
    }

    public string FormulaText
    {
        get
        {
            var sig = Signal;
            if (sig is null)
                return string.Empty;
            var unit = string.IsNullOrEmpty(sig.Unit) ? string.Empty : " " + sig.Unit;
            return $"Physical value = raw × {DbcInputValidator.FormatNumber(sig.Factor)} + ({DbcInputValidator.FormatNumber(sig.Offset)}){unit}";
        }
    }

    // ---------- Message tab ----------
    public string MessageName => Message?.Name ?? string.Empty;
    public string MessageIdDisplay => Message is null ? string.Empty : $"{DbcInputValidator.FormatId(Message.Id)} (dec {Message.Id})";
    public string MessageTypeText => Message is null ? string.Empty : DbcModelHelper.MessageFrameType(Main.Document, Message) == "extended"
        ? "Extended Frame (29-bit)"
        : "Standard Frame (11-bit)";
    public string MessageDlcText => Message is null ? string.Empty : $"{Message.Dlc} Byte ({Message.Dlc * 8} bit)";
    public string MessageSender => Message?.Sender ?? string.Empty;
    public string MessageTransmittersText => Message is null || Message.Transmitters.Count == 0 ? "—" : string.Join(", ", Message.Transmitters);
    public string MessageCycleText
    {
        get
        {
            if (Message is null)
                return "—";
            var info = DbcAttributeHelper.GetInfo(Main.Document, Message.Attributes, "GenMsgCycleTime");
            var star = !info.Explicit && Main.ShowDefaults ? " *" : string.Empty;
            return $"{(string.IsNullOrEmpty(info.Value) ? "0" : info.Value)}{star} ms";
        }
    }
    public string MessageSendTypeText
    {
        get
        {
            if (Message is null)
                return "—";
            var info = DbcAttributeHelper.GetInfo(Main.Document, Message.Attributes, "GenMsgSendType");
            var star = !info.Explicit && Main.ShowDefaults ? " *" : string.Empty;
            return $"{(string.IsNullOrEmpty(info.Value) ? "—" : info.Value)}{star}";
        }
    }
    public string MessageSignalCountText => (Message?.Signals.Count ?? 0).ToString(CultureInfo.InvariantCulture);
    public string MessageCommentText => string.IsNullOrEmpty(Message?.Comment) ? "—" : Message!.Comment!;

    public string BlockStartBitText => (Signal?.StartBit ?? 0).ToString(CultureInfo.InvariantCulture);
    public string BlockLengthText => $"{Signal?.Length ?? 0} bit";
    public string BlockByteOrderText => Signal?.ByteOrder == DbcByteOrder.BigEndian
        ? "Motorola (Big Endian) · @0"
        : "Intel (Little Endian) · @1";
    public string BitPositionsText => Signal is null ? "—" : BitLayoutHelper.FormatBitRanges(BitLayoutHelper.SignalBits(Signal));
    public string BitRangeText
    {
        get
        {
            if (Signal is null)
                return "—";
            var bits = BitLayoutHelper.SignalBits(Signal);
            return bits.Count == 0 ? "—" : $"{bits.Min()} … {bits.Max()}";
        }
    }
    public string OccupancyText
    {
        get
        {
            var msg = Message;
            if (msg is null)
                return string.Empty;
            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            var total = msg.Dlc * 8;
            var pct = total > 0 ? (int)Math.Round(layout.UsedBits * 100.0 / total) : 0;
            return $"{layout.UsedBits} / {total} bit ({pct}%)";
        }
    }
    public string LayoutStatusText
    {
        get
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return "Layout valid";
            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            return layout.ConflictMap.ContainsKey(sig.Name) || layout.OutOfRange.ContainsKey(sig.Name)
                ? "Check required"
                : "Layout valid";
        }
    }

    // ---------- Receivers tab ----------
    public string ReceiversTip => $"Click a node to add or remove it as receiver of {Signal?.Name}.";
    public bool HasReceiverOptions => ReceiverOptions.Count > 0;

    // ---------- ValueDescriptions tab ----------
    public string LinkedValueTableName => Signal is null ? string.Empty : DbcModelHelper.ValueTableName(Signal);
    public bool HasLinkedValueTable => !string.IsNullOrEmpty(LinkedValueTableName);
    public bool LinkedValueTableMissing => HasLinkedValueTable && Main.Document.FindValueTable(LinkedValueTableName) is null;
    public bool LinkedValueTableExists => HasLinkedValueTable && Main.Document.FindValueTable(LinkedValueTableName) is not null;
    public string LinkedValueTableHeader => $"Value Table · {LinkedValueTableName}";
    public bool CanImportValueTable
    {
        get
        {
            var table = string.IsNullOrEmpty(LinkedValueTableName) ? null : Main.Document.FindValueTable(LinkedValueTableName);
            return table is not null && table.Values.Count > 0;
        }
    }
    public string ValueTableHint => Signal is { ValueDescriptions.Count: > 0 }
        ? "当前存在本地 VAL_，优先使用下方本地值描述。"
        : "未定义本地 VAL_ 时，拆包和枚举下拉使用此值表条目。";
    public bool HasValueDescriptions => ValueDescriptions.Count > 0;
    public string SignalAttributesTitle => $"Signal Attributes (SG_) - {Signal?.Name}";

    // ---------- Attributes tab ----------
    public AttributeTableViewModel? SignalAttributes
    {
        get => _signalAttributes;
        private set => SetProperty(ref _signalAttributes, value);
    }

    // ---------- Comment tab ----------
    public string Comment
    {
        get => Signal?.Comment ?? string.Empty;
        set
        {
            var msg = Message;
            var sig = Signal;
            if (msg is null || sig is null)
                return;
            Main.SetSignalComment(msg, sig, value, "ds.comment");
        }
    }

    public string CommentCode => Signal is null || Message is null
        ? string.Empty
        : $"CM_ SG_ {Message.Id} {Signal.Name} \"{DbcText.Escape(Signal.Comment ?? string.Empty)}\";";

    public RelayCommand AddValueDescCommand { get; }
    public RelayCommand CreateValueTableCommand { get; }
    public RelayCommand ImportValueTableCommand { get; }

    public override void OnDocumentMutated(MutationKind kind)
    {
        switch (kind)
        {
            case MutationKind.DocumentReload:
            case MutationKind.Structure:
                RebuildAll();
                break;
            case MutationKind.Field:
                if (Main.SigTab == SignalTab.Receivers)
                    RebuildReceiverOptions();
                if (Main.SigTab == SignalTab.Attributes)
                    SignalAttributes?.RefreshStates();
                if (Main.SigTab == SignalTab.ValueDescriptions)
                    RefreshValueTableSection();
                RefreshComputed();
                break;
            case MutationKind.Selection:
                if (Main.SigTab == SignalTab.Receivers)
                    RebuildReceiverOptions();
                if (Main.SigTab == SignalTab.ValueDescriptions)
                    RebuildValueDescriptionSection();
                if (Main.SigTab == SignalTab.Attributes)
                    RefreshAttributes();
                break;
            case MutationKind.Options:
                SignalAttributes?.RefreshStates();
                RefreshComputed();
                break;
        }
    }

    public override void OnMessageIdChanged(uint oldId, uint newId)
    {
        if (_messageId == oldId)
            _messageId = newId;
    }

    public override void OnSignalRenamed(uint messageId, string oldName, string newName)
    {
        if (_messageId == messageId && _signalName == oldName)
            _signalName = newName;
    }

    private void AddValueDesc()
    {
        var msg = Message;
        var sig = Signal;
        if (msg is null || sig is null)
            return;
        Main.AddValueDescription(msg, sig);
    }

    private void CreateValueTable()
    {
        var msg = Message;
        var sig = Signal;
        if (msg is null || sig is null)
            return;
        Main.CreateValueTableForSignal(msg, sig);
    }

    private void ImportValueTable()
    {
        var msg = Message;
        var sig = Signal;
        if (msg is null || sig is null)
            return;
        Main.ImportValueTable(msg, sig);
    }

    private void RebuildAll()
    {
        RebuildValueDescriptionSection();
        RebuildReceiverOptions();
        RefreshAttributes();
        RefreshComputed();
        OnPropertyChanged(nameof(DisplayFormatOptions));
        OnPropertyChanged(nameof(ValueTableOptions));
    }

    private void RebuildValueDescriptionSection()
    {
        ValueDescriptions.Clear();
        var msg = Message;
        var sig = Signal;
        if (msg is not null && sig is not null)
        {
            foreach (var key in sig.ValueDescriptions.Keys)
                ValueDescriptions.Add(new ValueDescRowViewModel(Main, msg, sig, key));
        }

        RefreshValueTableSection();
    }

    private void RefreshValueTableSection()
    {
        LinkedValueTableChips.Clear();
        var table = string.IsNullOrEmpty(LinkedValueTableName) ? null : Main.Document.FindValueTable(LinkedValueTableName);
        if (table is not null)
        {
            foreach (var pair in table.Values)
                LinkedValueTableChips.Add($"{pair.Key} = {pair.Value}");
        }

        OnPropertyChanged(nameof(HasValueDescriptions));
        OnPropertyChanged(nameof(LinkedValueTableName));
        OnPropertyChanged(nameof(HasLinkedValueTable));
        OnPropertyChanged(nameof(LinkedValueTableMissing));
        OnPropertyChanged(nameof(LinkedValueTableExists));
        OnPropertyChanged(nameof(LinkedValueTableHeader));
        OnPropertyChanged(nameof(CanImportValueTable));
        OnPropertyChanged(nameof(ValueTableHint));
        ImportValueTableCommand.RaiseCanExecuteChanged();
    }

    private void RebuildReceiverOptions()
    {
        ReceiverOptions.Clear();
        var msg = Message;
        var sig = Signal;
        if (msg is null || sig is null)
        {
            OnPropertyChanged(nameof(HasReceiverOptions));
            return;
        }

        foreach (var name in DbcModelHelper.ReceiverNodesFor(Main.Document, sig))
        {
            var on = sig.Receivers.Contains(name);
            var extra = !Main.Document.Nodes.Any(n => n.Name == name);
            var nodeName = name;
            ReceiverOptions.Add(new NodeCheckViewModel
            {
                NodeName = nodeName,
                IsOn = on,
                IsExtra = extra,
                ToggleCommand = new RelayCommand(() => Main.ToggleReceiver(msg, sig, nodeName))
            });
        }

        OnPropertyChanged(nameof(HasReceiverOptions));
    }

    private void RefreshAttributes()
    {
        var sig = Signal;
        if (!ReferenceEquals(sig, _optionalAttributesTarget) || _signalAttributes is null)
        {
            _optionalAttributesTarget = sig;
            SignalAttributes = sig is null
                ? null
                : new AttributeTableViewModel(Main, Main.Document, DbcAttributeObjectType.Signal, sig.Attributes, "signal", string.Empty);
        }
        else
        {
            SignalAttributes.RefreshStates();
        }
    }

    private void RefreshComputed()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(MessageSummary));
        OnPropertyChanged(nameof(StartBitText));
        OnPropertyChanged(nameof(LengthText));
        OnPropertyChanged(nameof(ByteOrder));
        OnPropertyChanged(nameof(ValueType));
        OnPropertyChanged(nameof(Multiplex));
        OnPropertyChanged(nameof(ShowMuxValue));
        OnPropertyChanged(nameof(MuxValueText));
        OnPropertyChanged(nameof(DbcStatementText));
        OnPropertyChanged(nameof(HasWarning));
        OnPropertyChanged(nameof(WarningIsDanger));
        OnPropertyChanged(nameof(ShowDangerWarning));
        OnPropertyChanged(nameof(ShowWarnWarning));
        OnPropertyChanged(nameof(WarningText));
        OnPropertyChanged(nameof(HasValueDescriptions));
        OnPropertyChanged(nameof(SignalAttributesTitle));
        OnPropertyChanged(nameof(FactorText));
        OnPropertyChanged(nameof(OffsetText));
        OnPropertyChanged(nameof(MinText));
        OnPropertyChanged(nameof(MaxText));
        OnPropertyChanged(nameof(UnitText));
        OnPropertyChanged(nameof(InitialValueText));
        OnPropertyChanged(nameof(DisplayFormatSelected));
        OnPropertyChanged(nameof(ValueTableSelected));
        OnPropertyChanged(nameof(FormulaText));

        OnPropertyChanged(nameof(MessageName));
        OnPropertyChanged(nameof(MessageIdDisplay));
        OnPropertyChanged(nameof(MessageTypeText));
        OnPropertyChanged(nameof(MessageDlcText));
        OnPropertyChanged(nameof(MessageSender));
        OnPropertyChanged(nameof(MessageTransmittersText));
        OnPropertyChanged(nameof(MessageCycleText));
        OnPropertyChanged(nameof(MessageSendTypeText));
        OnPropertyChanged(nameof(MessageSignalCountText));
        OnPropertyChanged(nameof(MessageCommentText));
        OnPropertyChanged(nameof(BlockStartBitText));
        OnPropertyChanged(nameof(BlockLengthText));
        OnPropertyChanged(nameof(BlockByteOrderText));
        OnPropertyChanged(nameof(BitPositionsText));
        OnPropertyChanged(nameof(BitRangeText));
        OnPropertyChanged(nameof(OccupancyText));
        OnPropertyChanged(nameof(LayoutStatusText));

        OnPropertyChanged(nameof(ReceiversTip));
        OnPropertyChanged(nameof(HasReceiverOptions));

        OnPropertyChanged(nameof(LinkedValueTableName));
        OnPropertyChanged(nameof(HasLinkedValueTable));
        OnPropertyChanged(nameof(LinkedValueTableMissing));
        OnPropertyChanged(nameof(LinkedValueTableExists));
        OnPropertyChanged(nameof(LinkedValueTableHeader));
        OnPropertyChanged(nameof(CanImportValueTable));
        OnPropertyChanged(nameof(ValueTableHint));

        OnPropertyChanged(nameof(Comment));
        OnPropertyChanged(nameof(CommentCode));
        AddValueDescCommand.RaiseCanExecuteChanged();
        CreateValueTableCommand.RaiseCanExecuteChanged();
        ImportValueTableCommand.RaiseCanExecuteChanged();
    }
}
