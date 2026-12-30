using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.Comm;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;
using DBC.Parser.Parsing;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public sealed class NodeHeaderViewModel
{
    public string IndexText { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

public sealed class ReceiverCellViewModel
{
    public string NodeName { get; init; } = string.Empty;
    public bool IsOn { get; init; }
    public ICommand ToggleCommand { get; init; } = null!;
    public string Tooltip => IsOn ? $"Remove {NodeName} from receivers" : $"Add {NodeName} to receivers";
}

public sealed class ReceiverSignalRowViewModel
{
    public DbcSignal Signal { get; init; } = null!;
    public string Name { get; init; } = string.Empty;
    public Brush ColorBrush { get; init; } = UiBrushes.Blue;
    public string LayoutText { get; init; } = string.Empty;
    public ObservableCollection<ReceiverCellViewModel> Cells { get; init; } = new();
}

public sealed class LayoutMuxValueOption
{
    public int Value { get; init; }
    public string Label { get; init; } = string.Empty;
    public override string ToString() => Label;
}

public sealed class MessageDialogViewModel : DialogViewModelBase
{
    private uint _messageId;
    private AttributeTableViewModel? _messageAttributes;
    private AttributeTableViewModel? _signalAttributes;
    private DbcSignal? _signalAttributesTarget;
    private MessageTestViewModel? _test;
    private int _layoutVersion;
    private bool _syncingSignalSelection;
    private bool _syncingLayoutSelection;
    private MessageTab? _lastTab;

    public MessageDialogViewModel(MainViewModel main, uint messageId) : base(main)
    {
        _messageId = messageId;
        AddSignalCommand = new RelayCommand(AddSignal);
        RemoveSignalCommand = new RelayCommand(RemoveSignal, () => SelectedSignalRow is not null || Main.SelectedSignal is not null);
        StepStartMinusCommand = new RelayCommand(() => StepStart(-1));
        StepStartPlusCommand = new RelayCommand(() => StepStart(1));
        StepLengthMinusCommand = new RelayCommand(() => StepLength(-1));
        StepLengthPlusCommand = new RelayCommand(() => StepLength(1));
        SetIntelCommand = new RelayCommand(() => SetByteOrder(DbcByteOrder.LittleEndian));
        SetMotorolaCommand = new RelayCommand(() => SetByteOrder(DbcByteOrder.BigEndian));
        AutoArrangeCommand = new RelayCommand(AutoArrange, () => Message is { Signals.Count: > 0 });
        ToFrontCommand = new RelayCommand(() => ToFront(), () => SelectedLayoutSignal is not null);
        ToBackCommand = new RelayCommand(() => ToBack(), () => SelectedLayoutSignal is not null);
        RebuildAll();
    }

    public uint MessageId => _messageId;
    public override DialogKind Kind => DialogKind.Message;
    public override string IconKey => "message";
    public override double Width => 1080;
    public override double Height => 650;
    public override bool IsTargetValid => Message is not null;

    public DbcMessage? Message => Main.Document.FindMessage(_messageId);
    public override string Title
    {
        get
        {
            var msg = Message;
            return msg is null ? "Message" : $"Message - {msg.Name} [{DbcInputValidator.FormatId(msg.Id)}]";
        }
    }

    public int TabIndex
    {
        get => Main.MsgTabIndex;
        set => Main.MsgTabIndex = value;
    }

    public bool HasLayoutIssues
    {
        get
        {
            var msg = Message;
            return msg is not null && BitLayoutHelper.AnalyzeLayout(msg).HasIssues;
        }
    }

    public ObservableCollection<SignalRowViewModel> SignalRows { get; } = new();
    public ObservableCollection<ReceiverSignalRowViewModel> ReceiverRows { get; } = new();
    public ObservableCollection<NodeHeaderViewModel> ReceiverNodeHeaders { get; } = new();
    public ObservableCollection<string> ExtraReceivers { get; } = new();
    public ObservableCollection<LayoutMuxValueOption> LayoutMuxValueOptions { get; } = new();
    public ObservableCollection<ChoiceOption> LayoutMuxOptions { get; } = new();

    public string SignalCountText => (Message?.Signals.Count ?? 0).ToString(CultureInfo.InvariantCulture);
    public bool HasSignalRows => SignalRows.Count > 0;

    private string _name = string.Empty;
    private string _idText = string.Empty;
    private string _frameType = "standard";

    public string Name
    {
        get => Message?.Name ?? string.Empty;
        set
        {
            if (Message is null)
                return;
            Main.SetMessageName(Message, value, "def.name");
            OnPropertyChanged();
        }
    }

    public string FrameType
    {
        get => Message is null ? "standard" : DbcModelHelper.MessageFrameType(Main.Document, Message);
        set
        {
            if (Message is null)
                return;
            Main.SetMessageFrameType(Message, value);
            OnPropertyChanged();
        }
    }

    public string IdText
    {
        get => Message is null ? string.Empty : DbcInputValidator.FormatId(Message.Id);
        set
        {
            if (Message is null)
                return;
            Main.SetMessageId(Message, value, "def.id");
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<int> DlcOptions
    {
        get
        {
            var values = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 12, 16, 20, 24, 32, 48, 64 };
            var dlc = Message?.Dlc ?? 8;
            if (!values.Contains(dlc))
            {
                values.Add(dlc);
                values.Sort();
            }
            return values;
        }
    }

    public int SelectedDlc
    {
        get => Message?.Dlc ?? 8;
        set
        {
            if (Message is null)
                return;
            Main.SetMessageDlc(Message, value.ToString(CultureInfo.InvariantCulture), "def.dlc");
            OnPropertyChanged();
            OnPropertyChanged(nameof(DlcOptions));
        }
    }

    public string Transmitter => Message?.Sender ?? string.Empty;
    public string TxMethodText => Message is null ? "—" : DbcAttributeHelper.ColumnText(Main.Document, Message.Attributes, "GenMsgSendType", Main.ShowDefaults);
    public string CycleTimeReadText
    {
        get
        {
            if (Message is null)
                return "—";
            var text = DbcAttributeHelper.ColumnText(Main.Document, Message.Attributes, "GenMsgCycleTime", Main.ShowDefaults);
            return text == "—" ? "—" : $"{text} ms";
        }
    }

    public SignalRowViewModel? SelectedSignalRow
    {
        get
        {
            var sig = Main.SelectedSignal;
            if (sig is null)
                return null;
            return SignalRows.FirstOrDefault(r => ReferenceEquals(r.Signal, sig));
        }
        set
        {
            if (_syncingSignalSelection || value is null)
                return;
            if (ReferenceEquals(Main.SelectedSignal, value.Signal))
                return;
            if (Message is not null)
                Main.SelectSignal(Message, value.Signal);
        }
    }

    public bool CanRemoveSignal => Main.SelectedSignal is not null;

    public RelayCommand AddSignalCommand { get; }
    public RelayCommand RemoveSignalCommand { get; }

    public string MessageAttributesTitle => $"Message Attributes (BO_) - {Message?.Name}";
    public string SignalAttributesTitle => Main.SelectedSignal is { } sig
        ? $"Signal Attributes (SG_) - {sig.Name}"
        : "Signal Attributes (SG_)";

    public AttributeTableViewModel? MessageAttributes
    {
        get => _messageAttributes;
        private set => SetProperty(ref _messageAttributes, value);
    }

    public AttributeTableViewModel? SignalAttributes
    {
        get => _signalAttributes;
        private set => SetProperty(ref _signalAttributes, value);
    }

    public bool HasSelectedSignal => Main.SelectedSignal is not null;

    public string MessageComment
    {
        get => Message?.Comment ?? string.Empty;
        set
        {
            if (Message is null)
                return;
            Main.SetMessageComment(Message, value, "cm.msg");
        }
    }

    public string SignalComment
    {
        get => Main.SelectedSignal?.Comment ?? string.Empty;
        set
        {
            if (Message is null || Main.SelectedSignal is null)
                return;
            Main.SetSignalComment(Message, Main.SelectedSignal, value, "cm.sig");
        }
    }

    public string MessageCommentCode => Message is null
        ? string.Empty
        : $"CM_ BO_ {Message.Id} \"{DbcText.Escape(Message.Comment ?? string.Empty)}\";";

    public string SignalCommentCode
    {
        get
        {
            if (Message is null || Main.SelectedSignal is null)
                return string.Empty;
            return $"CM_ SG_ {Message.Id} {Main.SelectedSignal.Name} \"{DbcText.Escape(Main.SelectedSignal.Comment ?? string.Empty)}\";";
        }
    }

    public string CombinedCommentCode
    {
        get
        {
            var first = MessageCommentCode;
            var second = SignalCommentCode;
            return string.IsNullOrEmpty(second) ? first : first + Environment.NewLine + second;
        }
    }

    public string SignalCommentHeader => Main.SelectedSignal is { } sig
        ? $"Signal Comment (CM_ SG_) - {sig.Name}"
        : "Signal Comment (CM_ SG_)";

    // ---------- Layout tab ----------
    public int LayoutVersion
    {
        get => _layoutVersion;
        private set => SetProperty(ref _layoutVersion, value);
    }

    public DbcDocument Document => Main.Document;
    public IReadOnlyList<string> LayoutOrder => Message is null ? Array.Empty<string>() : Main.GetLayoutOrder(Message);
    public bool LayoutInvertBits
    {
        get => Main.LayoutInvertBits;
        set => Main.LayoutInvertBits = value;
    }

    public bool LayoutShowBitNumbers => Main.ShowBitNumbers;

    public DbcSignal? SelectedLayoutSignal => Main.SelectedSignal;

    public string LayoutMuxSignal
    {
        get => Main.LayoutMuxSignal;
        set
        {
            if (Main.LayoutMuxSignal == value)
                return;
            Main.LayoutMuxSignal = value ?? string.Empty;
            OnPropertyChanged();
        }
    }

    public ChoiceOption? LayoutMuxOptionSelected
    {
        get => LayoutMuxOptions.FirstOrDefault(o => o.Value == Main.LayoutMuxSignal) ?? LayoutMuxOptions.FirstOrDefault();
        set
        {
            if (value is null)
                return;
            if (Main.LayoutMuxSignal == value.Value)
                return;
            Main.LayoutMuxSignal = value.Value;
            OnPropertyChanged();
        }
    }

    public int LayoutMuxValueSelected
    {
        get
        {
            var info = ComputeMuxInfo();
            if (info.ActiveMux is null || info.Values.Count == 0)
                return 0;
            if (Main.LayoutMuxValue is int v && info.Values.Contains(v))
                return v;
            return info.Values[0];
        }
        set
        {
            if (Main.LayoutMuxValue == value)
                return;
            Main.LayoutMuxValue = value;
            OnPropertyChanged();
        }
    }

    public bool ShowLayoutMuxValueSelect => ComputeMuxInfo().ActiveMux is not null && ComputeMuxInfo().Values.Count > 0;

    public string LayoutStartText
    {
        get => (SelectedLayoutSignal?.StartBit ?? 0).ToString(CultureInfo.InvariantCulture);
        set
        {
            if (Message is null || SelectedLayoutSignal is null)
                return;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                Main.SetSignalStartBit(Message, SelectedLayoutSignal, number, "mx.start");
            OnPropertyChanged();
        }
    }

    public string LayoutLengthText
    {
        get => (SelectedLayoutSignal?.Length ?? 0).ToString(CultureInfo.InvariantCulture);
        set
        {
            if (Message is null || SelectedLayoutSignal is null)
                return;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                Main.SetSignalLength(Message, SelectedLayoutSignal, number, "mx.length");
            OnPropertyChanged();
        }
    }

    public bool CanStepStartMinus
    {
        get
        {
            var msg = Message;
            var sig = SelectedLayoutSignal;
            return msg is not null && sig is not null && sig.StartBit > 0
                   && BitLayoutHelper.BitsInRange(msg, sig, sig.StartBit - 1, sig.Length);
        }
    }

    public bool CanStepStartPlus
    {
        get
        {
            var msg = Message;
            var sig = SelectedLayoutSignal;
            if (msg is null || sig is null)
                return false;
            var total = Math.Max(0, msg.Dlc * 8);
            return sig.StartBit < Math.Max(0, total - 1)
                   && BitLayoutHelper.BitsInRange(msg, sig, sig.StartBit + 1, sig.Length);
        }
    }

    public bool CanStepLengthMinus => SelectedLayoutSignal is { Length: > 1 };

    public bool CanStepLengthPlus
    {
        get
        {
            var msg = Message;
            var sig = SelectedLayoutSignal;
            return msg is not null && sig is not null && sig.Length < BitLayoutHelper.MaxLengthAtStart(msg, sig);
        }
    }

    public bool IsIntel => SelectedLayoutSignal?.ByteOrder != DbcByteOrder.BigEndian;
    public bool IsMotorola => SelectedLayoutSignal?.ByteOrder == DbcByteOrder.BigEndian;

    public string LayoutOccupancyText
    {
        get
        {
            var msg = Message;
            if (msg is null)
                return "0/0 bits used (0%)";
            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            var total = msg.Dlc * 8;
            var pct = total > 0 ? (int)Math.Round(layout.UsedBits * 100.0 / total) : 0;
            return $"{layout.UsedBits}/{total} bits used ({pct}%)";
        }
    }

    public bool HasLayoutSelectedSignal => SelectedLayoutSignal is not null;
    public string LayoutSelectedName => SelectedLayoutSignal?.Name ?? string.Empty;
    public Brush LayoutSelectedColorBrush
    {
        get
        {
            var sig = SelectedLayoutSignal;
            if (sig is null)
                return UiBrushes.Transparent;
            var color = SignalColorPalette.ColorOf(Main.Document, sig);
            return SignalColorPalette.BlendBrush(color, 0.3);
        }
    }

    public string LayoutSelectedInfo
    {
        get
        {
            var sig = SelectedLayoutSignal;
            if (sig is null)
                return string.Empty;
            var order = sig.ByteOrder == DbcByteOrder.LittleEndian ? "Intel" : "Motorola";
            return $"{sig.StartBit}|{sig.Length} · {order}";
        }
    }

    public bool LayoutHasIssues => Message is not null && BitLayoutHelper.AnalyzeLayout(Message).HasIssues;
    public string LayoutIssueText => Message is null ? "Layout valid" : BitLayoutHelper.IssueText(BitLayoutHelper.AnalyzeLayout(Message));
    public bool HasLayoutMatrix => Message is { Dlc: > 0 };
    public string LayoutMatrixEmptyText => "DLC is 0. Set the data length in the Definition tab first.";

    public IReadOnlyList<DbcSignal> LayoutVisibleSignals
    {
        get
        {
            var msg = Message;
            if (msg is null)
                return Array.Empty<DbcSignal>();
            var byName = msg.Signals.ToDictionary(s => s.Name, StringComparer.Ordinal);
            var ordered = Main.GetLayoutOrder(msg).Select(n => byName.TryGetValue(n, out var s) ? s : null)
                .Where(s => s is not null).Select(s => s!).ToList();
            var info = ComputeMuxInfo();
            if (info.ActiveMux is null)
                return ordered;
            var activeValue = Main.LayoutMuxValue is int v && info.Values.Contains(v)
                ? v
                : (info.Values.Count > 0 ? info.Values[0] : 0);
            return ordered.Where(s => !s.IsMultiplexed || s.MultiplexValue == activeValue).ToList();
        }
    }

    public RelayCommand StepStartMinusCommand { get; }
    public RelayCommand StepStartPlusCommand { get; }
    public RelayCommand StepLengthMinusCommand { get; }
    public RelayCommand StepLengthPlusCommand { get; }
    public RelayCommand SetIntelCommand { get; }
    public RelayCommand SetMotorolaCommand { get; }
    public RelayCommand AutoArrangeCommand { get; }
    public RelayCommand ToFrontCommand { get; }
    public RelayCommand ToBackCommand { get; }

    public MessageTestViewModel? Test
    {
        get
        {
            var msg = Message;
            if (msg is null)
                return null;
            return _test ??= Main.GetTestState(msg);
        }
    }

    public bool HasExtraReceivers => ExtraReceivers.Count > 0;

    public void SetLayoutSelection(DbcSignal? sig)
    {
        if (Message is null || sig is null || _syncingLayoutSelection)
            return;
        if (ReferenceEquals(Main.SelectedSignal, sig))
            return;
        Main.SelectSignal(Message, sig);
    }

    public void OpenSignal(DbcSignal sig)
    {
        if (Message is not null)
            Main.OpenSignalDialog(Message, sig);
    }

    public void SelectSignalFromTest(DbcSignal sig)
    {
        if (Message is not null)
            Main.SelectSignal(Message, sig);
    }

    public void BeginDrag(DbcSignal sig)
    {
        Main.BeginSignalDrag();
    }

    public void PreviewDragMove(DbcSignal sig, int newStart)
    {
        if (Message is null)
            return;
        Main.MoveSignalLive(Message, sig, newStart);
    }

    public void CompleteDrag(DbcSignal sig, bool moved, bool canceled, int originalStart)
    {
        if (Message is null)
            return;
        Main.EndSignalDrag(moved, canceled, Message, sig, originalStart);
    }

    public void StepSelectedStart(int delta)
    {
        if (Message is null || Main.SelectedSignal is null)
            return;
        Main.StepSignalStart(Message, Main.SelectedSignal, delta);
    }

    public override void OnDocumentMutated(MutationKind kind)
    {
        if (kind == MutationKind.DocumentReload)
        {
            _test = null;
            OnPropertyChanged(nameof(Test));
        }

        switch (kind)
        {
            case MutationKind.DocumentReload:
            case MutationKind.Structure:
                RebuildAll();
                break;
            case MutationKind.Field:
                if (Main.MsgTab == MessageTab.Signals)
                    RebuildSignalRows();
                if (Main.MsgTab == MessageTab.Receivers)
                    RebuildReceiverRows();
                if (Main.MsgTab == MessageTab.Attributes)
                    RefreshAttributeStates();
                RefreshComputed();
                RefreshLayoutComputed();
                Test?.OnDocumentMutated(kind);
                break;
            case MutationKind.Selection:
            {
                var tabChanged = _lastTab != Main.MsgTab;
                _lastTab = Main.MsgTab;
                if (Main.MsgTab == MessageTab.Signals && tabChanged)
                    RebuildSignalRows();
                if (Main.MsgTab == MessageTab.Receivers && tabChanged)
                    RebuildReceiverRows();
                if (Main.MsgTab == MessageTab.Attributes)
                    RefreshAttributeStates();
                RefreshSelection();
                RefreshComputed();
                RefreshLayoutComputed();
                OnPropertyChanged(nameof(TabIndex));
                Test?.OnSelectionChanged();
                break;
            }
            case MutationKind.Options:
                if (Main.MsgTab == MessageTab.Signals)
                    RebuildSignalRows();
                if (Main.MsgTab == MessageTab.Attributes)
                    RefreshAttributeStates();
                RefreshComputed();
                RefreshLayoutComputed();
                Test?.OnDocumentMutated(kind);
                break;
        }
    }

    public override void OnMessageIdChanged(uint oldId, uint newId)
    {
        if (_messageId == oldId)
            _messageId = newId;
        _test?.OnMessageIdChanged(oldId, newId);
    }

    public override void OnSignalRenamed(uint messageId, string oldName, string newName)
    {
        if (Message is not null && Message.Id == messageId)
        {
            RefreshComputed();
            RefreshSelection();
            RefreshLayoutComputed();
        }
    }

    private void AddSignal()
    {
        Main.OpenAddSignalDialog(Message);
    }

    private void RemoveSignal()
    {
        if (Message is null || Main.SelectedSignal is null)
            return;
        Main.DeleteSignal(Message, Main.SelectedSignal);
        RefreshComputed();
    }

    private void StepStart(int delta)
    {
        if (Message is null || SelectedLayoutSignal is null)
            return;
        Main.StepSignalStart(Message, SelectedLayoutSignal, delta);
    }

    private void StepLength(int delta)
    {
        if (Message is null || SelectedLayoutSignal is null)
            return;
        Main.StepSignalLength(Message, SelectedLayoutSignal, delta);
    }

    private void SetByteOrder(DbcByteOrder order)
    {
        if (Message is null || SelectedLayoutSignal is null || SelectedLayoutSignal.ByteOrder == order)
            return;
        Main.SetSignalByteOrder(Message, SelectedLayoutSignal, order, "layout.byteOrder");
    }

    private void AutoArrange()
    {
        if (Message is not null)
            Main.AutoArrangeSignals(Message);
    }

    private void ToFront()
    {
        if (Message is not null && SelectedLayoutSignal is not null)
            Main.LayoutToFront(Message, SelectedLayoutSignal);
    }

    private void ToBack()
    {
        if (Message is not null && SelectedLayoutSignal is not null)
            Main.LayoutToBack(Message, SelectedLayoutSignal);
    }

    private void RebuildAll()
    {
        var msg = Message;
        _lastTab = Main.MsgTab;
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(Document));
        if (msg is null)
            return;
        RebuildSignalRows();
        RebuildReceiverRows();
        RebuildMuxOptions();
        RebuildAttributeTables();
        RefreshComputed();
        RefreshLayoutComputed();
        Test?.OnDocumentMutated(MutationKind.Structure);
    }

    private void RebuildSignalRows()
    {
        _syncingSignalSelection = true;
        try
        {
            SignalRows.Clear();
            var msg = Message;
            if (msg is null)
                return;
            var lookup = BuildGroupLookup(Main.Document);
            foreach (var sig in msg.Signals)
                SignalRows.Add(new SignalRowViewModel(Main, msg, sig, GetGroupNames(lookup, msg, sig)));
        }
        finally
        {
            _syncingSignalSelection = false;
        }
    }

    private static Dictionary<uint, Dictionary<string, List<string>>> BuildGroupLookup(DbcDocument doc)
    {
        var lookup = new Dictionary<uint, Dictionary<string, List<string>>>();
        foreach (var group in doc.SignalGroups)
        {
            if (!lookup.TryGetValue(group.MessageId, out var bySig))
                lookup[group.MessageId] = bySig = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var name in group.Signals)
            {
                if (!bySig.TryGetValue(name, out var list))
                    bySig[name] = list = new List<string>();
                list.Add(group.Name);
            }
        }

        return lookup;
    }

    private static IReadOnlyList<string> GetGroupNames(Dictionary<uint, Dictionary<string, List<string>>> lookup, DbcMessage msg, DbcSignal sig) =>
        lookup.TryGetValue(msg.Id, out var bySig) && bySig.TryGetValue(sig.Name, out var names)
            ? names
            : Array.Empty<string>();

    private void RebuildReceiverRows()
    {
        var msg = Message;
        if (msg is null)
            return;
        ReceiverNodeHeaders.Clear();
        var doc = Main.Document;
        for (var i = 0; i < doc.Nodes.Count; i++)
            ReceiverNodeHeaders.Add(new NodeHeaderViewModel { IndexText = i.ToString(CultureInfo.InvariantCulture), Name = doc.Nodes[i].Name });

        ReceiverRows.Clear();
        foreach (var sig in msg.Signals)
        {
            var row = new ReceiverSignalRowViewModel
            {
                Signal = sig,
                Name = sig.Name,
                ColorBrush = SignalColorPalette.BrushOf(doc, sig),
                LayoutText = $"{sig.StartBit}|{sig.Length}"
            };
            foreach (var node in doc.Nodes)
            {
                var on = sig.Receivers.Contains(node.Name);
                var nodeName = node.Name;
                row.Cells.Add(new ReceiverCellViewModel
                {
                    NodeName = nodeName,
                    IsOn = on,
                    ToggleCommand = new RelayCommand(() => Main.ToggleReceiver(msg, sig, nodeName))
                });
            }

            ReceiverRows.Add(row);
        }

        ExtraReceivers.Clear();
        var extra = new List<string>();
        foreach (var sig in msg.Signals)
        {
            foreach (var receiver in sig.Receivers)
            {
                if (!doc.Nodes.Any(n => n.Name == receiver) && !extra.Contains(receiver))
                    extra.Add(receiver);
            }
        }

        foreach (var name in extra)
            ExtraReceivers.Add(name);
        OnPropertyChanged(nameof(HasExtraReceivers));
    }

    private void RebuildAttributeTables()
    {
        var msg = Message;
        if (msg is null)
            return;
        MessageAttributes = new AttributeTableViewModel(Main, Main.Document, DbcAttributeObjectType.Message, msg.Attributes, "message", string.Empty);
        var sig = Main.SelectedSignal;
        _signalAttributesTarget = sig;
        SignalAttributes = sig is null
            ? null
            : new AttributeTableViewModel(Main, Main.Document, DbcAttributeObjectType.Signal, sig.Attributes, "signal", string.Empty);
        OnPropertyChanged(nameof(MessageAttributesTitle));
        OnPropertyChanged(nameof(SignalAttributesTitle));
    }

    private void RefreshAttributeStates()
    {
        MessageAttributes?.RefreshStates();
        SignalAttributes?.RefreshStates();
        OnPropertyChanged(nameof(MessageAttributesTitle));
        OnPropertyChanged(nameof(SignalAttributesTitle));
    }

    private void RefreshSelection()
    {
        var sig = Main.SelectedSignal;
        if (!ReferenceEquals(sig, _signalAttributesTarget))
        {
            _signalAttributesTarget = sig;
            SignalAttributes = sig is null
                ? null
                : new AttributeTableViewModel(Main, Main.Document, DbcAttributeObjectType.Signal, sig.Attributes, "signal", string.Empty);
        }

        SignalAttributes?.RefreshStates();
        OnPropertyChanged(nameof(SelectedSignalRow));
        OnPropertyChanged(nameof(CanRemoveSignal));
        OnPropertyChanged(nameof(MessageAttributesTitle));
        OnPropertyChanged(nameof(SignalAttributesTitle));
    }

    private void RefreshComputed()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(IdText));
        OnPropertyChanged(nameof(FrameType));
        OnPropertyChanged(nameof(DlcOptions));
        OnPropertyChanged(nameof(SelectedDlc));
        OnPropertyChanged(nameof(Transmitter));
        OnPropertyChanged(nameof(TxMethodText));
        OnPropertyChanged(nameof(CycleTimeReadText));
        OnPropertyChanged(nameof(SignalCountText));
        OnPropertyChanged(nameof(HasSignalRows));
        OnPropertyChanged(nameof(HasLayoutIssues));
        OnPropertyChanged(nameof(SelectedSignalRow));
        OnPropertyChanged(nameof(CanRemoveSignal));
        OnPropertyChanged(nameof(MessageComment));
        OnPropertyChanged(nameof(SignalComment));
        OnPropertyChanged(nameof(MessageCommentCode));
        OnPropertyChanged(nameof(SignalCommentCode));
        OnPropertyChanged(nameof(CombinedCommentCode));
        OnPropertyChanged(nameof(SignalCommentHeader));
        OnPropertyChanged(nameof(HasSelectedSignal));
        OnPropertyChanged(nameof(MessageAttributesTitle));
        OnPropertyChanged(nameof(SignalAttributesTitle));
        OnPropertyChanged(nameof(HasExtraReceivers));
        RemoveSignalCommand.RaiseCanExecuteChanged();
        AutoArrangeCommand.RaiseCanExecuteChanged();
    }

    private void RefreshLayoutComputed()
    {
        RebuildMuxOptions();
        OnPropertyChanged(nameof(LayoutOrder));
        OnPropertyChanged(nameof(SelectedLayoutSignal));
        OnPropertyChanged(nameof(LayoutMuxSignal));
        OnPropertyChanged(nameof(LayoutMuxOptionSelected));
        OnPropertyChanged(nameof(LayoutMuxValueSelected));
        OnPropertyChanged(nameof(ShowLayoutMuxValueSelect));
        OnPropertyChanged(nameof(LayoutStartText));
        OnPropertyChanged(nameof(LayoutLengthText));
        OnPropertyChanged(nameof(CanStepStartMinus));
        OnPropertyChanged(nameof(CanStepStartPlus));
        OnPropertyChanged(nameof(CanStepLengthMinus));
        OnPropertyChanged(nameof(CanStepLengthPlus));
        OnPropertyChanged(nameof(IsIntel));
        OnPropertyChanged(nameof(IsMotorola));
        OnPropertyChanged(nameof(LayoutOccupancyText));
        OnPropertyChanged(nameof(HasLayoutSelectedSignal));
        OnPropertyChanged(nameof(LayoutSelectedName));
        OnPropertyChanged(nameof(LayoutSelectedColorBrush));
        OnPropertyChanged(nameof(LayoutSelectedInfo));
        OnPropertyChanged(nameof(LayoutHasIssues));
        OnPropertyChanged(nameof(LayoutIssueText));
        OnPropertyChanged(nameof(HasLayoutMatrix));
        OnPropertyChanged(nameof(LayoutVisibleSignals));
        OnPropertyChanged(nameof(LayoutInvertBits));
        OnPropertyChanged(nameof(LayoutShowBitNumbers));
        LayoutVersion++;
        ToFrontCommand.RaiseCanExecuteChanged();
        ToBackCommand.RaiseCanExecuteChanged();
    }

    private (DbcSignal? ActiveMux, List<int> Values) ComputeMuxInfo()
    {
        var msg = Message;
        if (msg is null)
            return (null, new List<int>());
        var muxSignals = msg.Signals.Where(s => s.IsMultiplexor).ToList();
        var active = muxSignals.FirstOrDefault(s => s.Name == Main.LayoutMuxSignal);
        var values = msg.Signals.Where(s => s.IsMultiplexed)
            .Select(s => s.MultiplexValue).Distinct().OrderBy(v => v).ToList();
        return (active, values);
    }

    private void RebuildMuxOptions()
    {
        var msg = Message;
        var desiredMux = msg is null
            ? new List<string>()
            : msg.Signals.Where(s => s.IsMultiplexor).Select(s => s.Name).ToList();
        var currentMux = LayoutMuxOptions.Skip(1).Select(o => o.Value).ToList();
        if (!currentMux.SequenceEqual(desiredMux) || LayoutMuxOptions.Count == 0)
        {
            LayoutMuxOptions.Clear();
            LayoutMuxOptions.Add(new ChoiceOption { Value = string.Empty, Label = "-- No Multiplexor --" });
            foreach (var name in desiredMux)
                LayoutMuxOptions.Add(new ChoiceOption { Value = name, Label = name });
        }

        var desiredValues = ComputeMuxInfo().Values;
        var currentValues = LayoutMuxValueOptions.Select(o => o.Value).ToList();
        if (!currentValues.SequenceEqual(desiredValues))
        {
            LayoutMuxValueOptions.Clear();
            foreach (var value in desiredValues)
                LayoutMuxValueOptions.Add(new LayoutMuxValueOption { Value = value, Label = $"m{value}" });
        }
    }

    public override void Dispose()
    {
    }
}
