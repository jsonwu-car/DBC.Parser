using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public sealed class MuxBranchOption
{
    public int Value { get; init; }
    public string Label { get; init; } = string.Empty;
    public override string ToString() => Label;
}

public sealed class TestEnumChoice
{
    public long Value { get; init; }
    public string Label { get; init; } = string.Empty;
    public bool IsPlaceholder { get; init; }
    public double DisplayValue { get; init; }
    public override string ToString() => Label;
}

public sealed class TestMuxContext
{
    public DbcSignal? Muxor { get; init; }
    public int MuxRaw { get; init; }
    public List<int> MuxValues { get; init; } = new();

    public bool IsActive(DbcSignal sig)
    {
        if (!sig.IsMultiplexed)
            return true;
        if (Muxor is null)
            return true;
        return sig.MultiplexValue == MuxRaw;
    }
}

public sealed class TestByteViewModel : ViewModelBase
{
    private bool _isInSelectedSignal;
    private readonly MessageTestViewModel _owner;

    public TestByteViewModel(MessageTestViewModel owner, int index)
    {
        _owner = owner;
        Index = index;
    }

    public int Index { get; }
    public string Label => $"B{Index}";
    public string HexText
    {
        get => _owner.GetByteText(Index);
        set
        {
            if (_owner.IsSyncing)
                return;
            _owner.ApplyByte(Index, value);
        }
    }

    public bool IsInSelectedSignal
    {
        get => _isInSelectedSignal;
        set => SetProperty(ref _isInSelectedSignal, value);
    }

    public void NotifyTextChanged() => OnPropertyChanged(nameof(HexText));
}

public sealed class TestSignalRowViewModel : ViewModelBase
{
    private readonly MessageTestViewModel _owner;
    private DecodedSignal _decoded;
    private bool _active = true;
    private bool _selected;
    private string _rawText = "0";
    private string _physText = "0";
    private string _rawHexText = string.Empty;
    private bool _hasEnum;
    private List<TestEnumChoice> _enumOptions = new();
    private long _enumSelected = long.MinValue;
    private bool _hasQuantNote;
    private string _quantNoteText = string.Empty;
    private bool _outOfRange;
    private bool _inRange = true;

    public TestSignalRowViewModel(MessageTestViewModel owner, DbcSignal signal)
    {
        _owner = owner;
        Signal = signal;
        ColorBrush = SignalColorPalette.BrushOf(owner.Main.Document, signal);
        _decoded = new DecodedSignal();
    }

    public DbcSignal Signal { get; }
    public string Name => Signal.Name;
    public Brush ColorBrush { get; }
    public bool IsMuxor => Signal.MultiplexKind == DbcMultiplexKind.Multiplexor;
    public bool IsMuxed => Signal.MultiplexKind == DbcMultiplexKind.Multiplexed;
    public bool HasMuxChip => Signal.MultiplexKind != DbcMultiplexKind.None;
    public string MuxChipText => IsMuxor ? "M" : IsMuxed ? $"m{Signal.MultiplexValue}" : string.Empty;
    public Brush MuxChipBackground => IsMuxor
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF6E6"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8FAF6"));
    public Brush MuxChipBorder => IsMuxor
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5DFB8"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C4EFE8"));
    public Brush MuxChipForeground => IsMuxor
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309"))
        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F766E"));
    public string ValueTypeLabel => Signal.ValueType switch
    {
        DbcValueType.Float => "IEEE Float",
        DbcValueType.Double => "IEEE Double",
        _ => Signal.IsSigned ? "Signed" : "Unsigned"
    };
    public string MetaLineText => ValueTypeLabel + (_inRange ? string.Empty : " · 超出 DLC 位域");
    public string StartLenText => $"{Signal.StartBit}|{Signal.Length}";
    public string OrderShort => Signal.ByteOrder == DbcByteOrder.BigEndian ? "Motorola" : "Intel";
    public bool IsFloat => Signal.ValueType is DbcValueType.Float or DbcValueType.Double;
    public bool HasRawHex => !IsFloat;
    public string RawHexText => _rawHexText;
    public bool HasUnit => !string.IsNullOrEmpty(Signal.Unit);
    public string UnitText => Signal.Unit;
    public string RawText
    {
        get => _rawText;
        set
        {
            if (_owner.IsSyncing)
                return;
            _owner.ApplyRaw(this, value);
        }
    }

    public string PhysText
    {
        get => _physText;
        set
        {
            if (_owner.IsSyncing)
                return;
            _owner.ApplyPhys(this, value);
        }
    }

    public bool HasQuantNote => _hasQuantNote;
    public string QuantNoteText => _quantNoteText;
    public bool HasEnum => _hasEnum;
    public IReadOnlyList<TestEnumChoice> EnumOptions => _enumOptions;
    public long EnumSelectedValue
    {
        get => _enumSelected;
        set
        {
            if (_owner.IsSyncing || value == long.MinValue)
                return;
            _owner.ApplyEnum(this, value);
        }
    }

    public string RangeText { get; private set; } = string.Empty;
    public string FormulaText { get; private set; } = string.Empty;
    public bool IsSelected => _selected;
    public bool IsInactive => !_active;
    public bool IsOutOfRange => _outOfRange;
    public bool HasOutOfRangeBadge => _outOfRange;
    public bool MuxBadgeIsBlue => IsMuxor;
    public bool MuxBadgeIsGreen => !IsMuxor && _active;
    public bool MuxBadgeIsMuted => !IsMuxor && !_active;
    public string MuxBadgeText => IsMuxor ? "复用器" : _active ? "Active" : $"未激活 m{Signal.MultiplexValue}";

    public DecodedSignal Decoded => _decoded;

    public void Refresh(TestMuxContext context)
    {
        _decoded = _owner.Decode(Signal);
        _active = context.IsActive(Signal);
        _selected = _owner.Main.SelectedSignalName == Signal.Name;
        var rKey = "r:" + Signal.Name;
        var pKey = "p:" + Signal.Name;
        _rawText = _owner.TryGetDraft(rKey, out var rd) ? rd : _decoded.RawText;
        _physText = _owner.TryGetDraft(pKey, out var pd) ? pd : _decoded.PhysText;
        _inRange = _decoded.InRange;
        _rawHexText = MessageFrameCodec.RawHexText(Signal, _decoded);

        var factor = Signal.Factor;
        var offset = Signal.Offset;
        var minV = Signal.Minimum;
        var maxV = Signal.Maximum;
        var hasRange = maxV > minV;
        _outOfRange = hasRange && double.IsFinite(_decoded.Phys) && (_decoded.Phys < minV - 1e-9 || _decoded.Phys > maxV + 1e-9);
        var draftPhysParsed = false;
        var draftPhysNumber = 0.0;
        if (_owner.TryGetDraft(pKey, out var pDraft))
        {
            var text = (pDraft ?? string.Empty).Trim();
            if (text.Length > 0 && DbcInputValidator.TryParseDouble(text, out var parsed))
            {
                draftPhysParsed = true;
                draftPhysNumber = parsed;
            }
        }

        _hasQuantNote = draftPhysParsed && Math.Abs(draftPhysNumber - _decoded.Phys) > 1e-9;
        _quantNoteText = _hasQuantNote ? $"按精度换算后物理值 = {_decoded.PhysText}" : string.Empty;
        RangeText = MessageFrameCodec.FormatRangeText(Signal, minV, maxV, Signal.Unit);
        FormulaText = $"×{DbcInputValidator.FormatNumber(factor)} + {DbcInputValidator.FormatNumber(offset)}";

        var vdInfo = _owner.GetValueDescriptionInfo(Signal);
        _hasEnum = vdInfo.Items.Count > 0;
        if (_hasEnum)
        {
            var options = new List<TestEnumChoice>
            {
                new()
                {
                    Value = long.MinValue,
                    Label = $"Raw {_decoded.RawText}（无匹配枚举）",
                    IsPlaceholder = true
                }
            };
            var matched = false;
            _enumSelected = long.MinValue;
            foreach (var pair in vdInfo.Items)
            {
                options.Add(new TestEnumChoice
                {
                    Value = pair.Key,
                    Label = $"{pair.Value} ({pair.Key})",
                    DisplayValue = pair.Key
                });
                var eq = _decoded.RawBig.HasValue
                    ? (double)pair.Key == (double)_decoded.RawBig.Value
                    : pair.Key == _decoded.RawNumber;
                if (eq)
                {
                    matched = true;
                    _enumSelected = pair.Key;
                }
            }

            if (!matched)
                _enumSelected = long.MinValue;
            _enumOptions = options;
        }

        OnPropertyChanged(nameof(IsSelected));
        OnPropertyChanged(nameof(IsInactive));
        OnPropertyChanged(nameof(IsOutOfRange));
        OnPropertyChanged(nameof(HasOutOfRangeBadge));
        OnPropertyChanged(nameof(MuxBadgeIsBlue));
        OnPropertyChanged(nameof(MuxBadgeIsGreen));
        OnPropertyChanged(nameof(MuxBadgeIsMuted));
        OnPropertyChanged(nameof(MuxBadgeText));
        OnPropertyChanged(nameof(RawText));
        OnPropertyChanged(nameof(PhysText));
        OnPropertyChanged(nameof(RawHexText));
        OnPropertyChanged(nameof(MetaLineText));
        OnPropertyChanged(nameof(HasQuantNote));
        OnPropertyChanged(nameof(QuantNoteText));
        OnPropertyChanged(nameof(HasEnum));
        OnPropertyChanged(nameof(EnumOptions));
        OnPropertyChanged(nameof(EnumSelectedValue));
        OnPropertyChanged(nameof(RangeText));
        OnPropertyChanged(nameof(FormulaText));
    }
}

public sealed class MessageTestViewModel : ViewModelBase
{
    private uint _messageId;
    private DbcDocument? _docRef;
    private byte[] _bytes = Array.Empty<byte>();
    private byte[] _initBytes = Array.Empty<byte>();
    private readonly Dictionary<string, string> _drafts = new();
    private string _status = string.Empty;
    private bool _syncing;
    private bool _refreshing;

    public MessageTestViewModel(MainViewModel main, uint messageId)
    {
        Main = main;
        _messageId = messageId;
        _status = "就绪：可直接修改任意字节、总线原始值或物理值进行双向联动测试";
        FillZeroCommand = new Comm.RelayCommand(() => Fill(0));
        FillFFCommand = new Comm.RelayCommand(() => Fill(1));
        FillRandomCommand = new Comm.RelayCommand(() => Fill(2));
        ResetInitialCommand = new Comm.RelayCommand(ResetInitial);
        CopyHexCommand = new Comm.RelayCommand(CopyHex);
        SyncFrame();
        SyncRows();
        RefreshAll();
    }

    public System.Windows.Input.ICommand FillZeroCommand { get; }
    public System.Windows.Input.ICommand FillFFCommand { get; }
    public System.Windows.Input.ICommand FillRandomCommand { get; }
    public System.Windows.Input.ICommand ResetInitialCommand { get; }
    public System.Windows.Input.ICommand CopyHexCommand { get; }

    public void SelectSignal(DbcSignal? sig)
    {
        if (sig is null || Message is null)
            return;
        Main.SelectSignal(Message, sig);
    }

    public MainViewModel Main { get; }
    public DbcMessage? Message => Main.Document.FindMessage(_messageId);
    public bool IsSyncing => _syncing;

    public ObservableCollection<TestByteViewModel> Bytes { get; } = new();
    public ObservableCollection<TestSignalRowViewModel> SignalRows { get; } = new();
    public ObservableCollection<MuxBranchOption> MuxBranchOptions { get; } = new();

    public int Dlc => _bytes.Length;
    public int TotalBits => _bytes.Length * 8;
    public string DlcBadgeText => $"DLC {Dlc} · {TotalBits} bit";
    public int ByteGridColumns => Dlc <= 16 ? Math.Max(1, Dlc) : 16;
    public bool HasBytes => _bytes.Length > 0;
    public bool HasSignalRows => SignalRows.Count > 0;
    public bool IsEmptySignals => SignalRows.Count == 0;
    public string EmptySignalsText => "此报文暂无信号。可在 Signals 页或 Layout 页添加信号。";

    public string SummarySubText
    {
        get
        {
            var msg = Message;
            if (msg is null)
                return string.Empty;
            var used = UsedBitsCount();
            var changed = 0;
            for (var i = 0; i < _bytes.Length; i++)
            {
                if (i < _initBytes.Length && _bytes[i] != _initBytes[i])
                    changed++;
            }

            return $"{msg.Signals.Count} 个信号 · 已占 {used}/{TotalBits} bit · 与初始快照相比 {changed} 字节不同";
        }
    }

    public bool HasMuxor => Message?.Signals.Any(s => s.IsMultiplexor) == true;
    public string MuxSignalName => Message?.Signals.FirstOrDefault(s => s.IsMultiplexor)?.Name ?? string.Empty;
    public string MuxCurrentValueText => ComputeMuxContext().MuxRaw.ToString(CultureInfo.InvariantCulture);
    public int SelectedMuxBranchValue
    {
        get => ComputeMuxContext().MuxRaw;
        set
        {
            if (_syncing)
                return;
            var ctx = ComputeMuxContext();
            if (ctx.Muxor is null || ctx.Muxor is null || value == ctx.MuxRaw)
                return;
            MessageFrameCodec.PackRawInteger(ctx.Muxor, new BigInteger(value), _bytes);
            ClearDrafts();
            _status = $"复用分支切换至 m{value}（{ctx.Muxor.Name} = {value}）";
            RefreshAll();
        }
    }

    public string StatusText => _status;
    public string StatusTextDisplay => _status.Length > 64 ? _status.Substring(0, 64) + "…" : _status;

    public void OnMessageIdChanged(uint oldId, uint newId)
    {
        if (_messageId == oldId)
            _messageId = newId;
    }

    public void OnSelectionChanged()
    {
        RefreshAll();
    }

    public void OnDocumentMutated(MutationKind kind)
    {
        if (kind == MutationKind.DocumentReload)
        {
            if (!ReferenceEquals(_docRef, Main.Document))
            {
                _drafts.Clear();
                _bytes = Array.Empty<byte>();
                _initBytes = Array.Empty<byte>();
                _docRef = null;
                _status = "就绪：可直接修改任意字节、总线原始值或物理值进行双向联动测试";
            }

            SyncFrame();
            SyncRows();
            RefreshAll();
            return;
        }

        if (kind is MutationKind.Field or MutationKind.Structure or MutationKind.Find)
        {
            SyncFrame();
            SyncRows();
            RefreshAll();
        }
        else if (kind == MutationKind.Selection)
        {
            RefreshAll();
        }
    }

    private void SyncRows()
    {
        var msg = Message;
        if (msg is null)
        {
            SignalRows.Clear();
            OnPropertyChanged(nameof(HasSignalRows));
            OnPropertyChanged(nameof(IsEmptySignals));
            return;
        }

        var same = SignalRows.Count == msg.Signals.Count
                   && SignalRows.Select(r => r.Signal).SequenceEqual(msg.Signals)
                   && SignalRows.Select(r => r.Name).SequenceEqual(msg.Signals.Select(s => s.Name));
        if (same)
            return;
        SignalRows.Clear();
        foreach (var sig in msg.Signals)
            SignalRows.Add(new TestSignalRowViewModel(this, sig));
        OnPropertyChanged(nameof(HasSignalRows));
        OnPropertyChanged(nameof(IsEmptySignals));
    }

    private void SyncFrame()
    {
        if (!ReferenceEquals(_docRef, Main.Document))
        {
            _docRef = Main.Document;
            var dlc0 = Math.Max(0, Math.Min(64, Message?.Dlc ?? 0));
            _bytes = new byte[dlc0];
            _initBytes = new byte[dlc0];
            _drafts.Clear();
        }

        var dlc = Math.Max(0, Math.Min(64, Message?.Dlc ?? 0));
        if (_bytes.Length != dlc)
        {
            var next = new byte[dlc];
            var init = new byte[dlc];
            for (var i = 0; i < Math.Min(dlc, _bytes.Length); i++)
                next[i] = _bytes[i];
            for (var i = 0; i < Math.Min(dlc, _initBytes.Length); i++)
                init[i] = _initBytes[i];
            _bytes = next;
            _initBytes = init;
            _drafts.Clear();
        }

        while (Bytes.Count < dlc)
            Bytes.Add(new TestByteViewModel(this, Bytes.Count));
        while (Bytes.Count > dlc)
            Bytes.RemoveAt(Bytes.Count - 1);
    }

    public string GetByteText(int index)
    {
        if (index < 0 || index >= _bytes.Length)
            return string.Empty;
        if (TryGetDraft("byte:" + index, out var draft))
            return draft;
        return MessageFrameCodec.HexByteText(_bytes[index]);
    }

    public bool TryGetDraft(string key, out string value) => _drafts.TryGetValue(key, out value!);

    public void ApplyByte(int index, string? input)
    {
        if (index < 0 || index >= _bytes.Length)
            return;
        var key = "byte:" + index;
        var clean = (input ?? string.Empty).Trim();
        if (clean.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            clean = clean.Substring(2);
        if (clean.Length is < 1 or > 2 || !clean.All(Uri.IsHexDigit))
        {
            _drafts.Remove(key);
            return;
        }

        var value = byte.Parse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        _bytes[index] = value;
        ClearDrafts(key);
        _drafts[key] = input ?? string.Empty;
        _status = $"Byte {index} ← 0x{MessageFrameCodec.HexByteText(value)}（已拆包刷新信号）";
        RefreshAll();
    }

    public DecodedSignal Decode(DbcSignal signal) => MessageFrameCodec.Decode(signal, _bytes);

    public void ApplyRaw(TestSignalRowViewModel row, string? value)
    {
        if (Message is null)
            return;
        var sig = row.Signal;
        var key = "r:" + sig.Name;
        var text = (value ?? string.Empty).Trim();
        var ok = false;
        if (sig.ValueType is DbcValueType.Float or DbcValueType.Double)
        {
            if (text.Length > 0 && DbcInputValidator.TryParseDouble(text, out var number))
                ok = MessageFrameCodec.PackRawNumber(sig, number, _bytes);
        }
        else
        {
            var parsed = MessageFrameCodec.ParseRawBigInt(value);
            if (parsed is not null)
                ok = MessageFrameCodec.PackRawInteger(sig, parsed.Value, _bytes);
        }

        if (!ok)
        {
            _drafts.Remove(key);
            return;
        }

        var switched = AutoSwitchTestMux(sig);
        ClearDrafts(key);
        _drafts[key] = value ?? string.Empty;
        Main.SelectSignal(Message, sig);
        _status = $"{sig.Name} 总线值已装包{(switched is not null ? $"，复用器自动切至 m{switched}" : string.Empty)}";
        RefreshAll();
    }

    public void ApplyPhys(TestSignalRowViewModel row, string? value)
    {
        if (Message is null)
            return;
        var sig = row.Signal;
        var key = "p:" + sig.Name;
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0 || !DbcInputValidator.TryParseDouble(text, out var number))
        {
            _drafts.Remove(key);
            return;
        }

        if (!MessageFrameCodec.PackPhysical(sig, number, _bytes))
        {
            _drafts.Remove(key);
            return;
        }

        var switched = AutoSwitchTestMux(sig);
        ClearDrafts(key);
        _drafts[key] = value ?? string.Empty;
        Main.SelectSignal(Message, sig);
        _status = $"{sig.Name} 物理值已换算装包{(switched is not null ? $"，复用器自动切至 m{switched}" : string.Empty)}";
        RefreshAll();
    }

    public void ApplyEnum(TestSignalRowViewModel row, long value)
    {
        if (Message is null)
            return;
        var sig = row.Signal;
        MessageFrameCodec.PackRawInteger(sig, new BigInteger(value), _bytes);
        var switched = AutoSwitchTestMux(sig);
        ClearDrafts();
        Main.SelectSignal(Message, sig);
        _status = $"{sig.Name} 设为枚举值 {value}{(switched is not null ? $"（复用器自动切至 m{switched}）" : string.Empty)}";
        RefreshAll();
    }

    public void Fill(int mode)
    {
        var random = new Random();
        for (var i = 0; i < _bytes.Length; i++)
            _bytes[i] = mode == 1 ? (byte)0xFF : mode == 2 ? (byte)random.Next(256) : (byte)0;
        ClearDrafts();
        _status = mode == 1 ? "已填充全 0xFF 并拆包" : mode == 2 ? "已生成随机数据帧并拆包" : "已清零全部字节（全 0x00）";
        RefreshAll();
    }

    public void ResetInitial()
    {
        _bytes = (_initBytes.Length == _bytes.Length ? _initBytes : new byte[_bytes.Length]).ToArray();
        ClearDrafts();
        _status = "已恢复初始快照并重新拆包";
        RefreshAll();
    }

    public void CopyHex()
    {
        var text = string.Join(" ", _bytes.Select(MessageFrameCodec.HexByteText));
        try
        {
            Clipboard.SetText(text);
            Main.ShowToast($"已复制 Hex 数据帧：{text}", ToastKind.Success);
        }
        catch
        {
            Main.ShowToast($"复制失败，请手动复制：{text}", ToastKind.Info);
        }
    }

    private void ClearDrafts(string? keepKey = null)
    {
        foreach (var key in _drafts.Keys.Where(k => k != keepKey).ToList())
            _drafts.Remove(key);
    }

    private int? AutoSwitchTestMux(DbcSignal sig)
    {
        if (!sig.IsMultiplexed || Message is null)
            return null;
        var muxor = Message.Signals.FirstOrDefault(s => s.IsMultiplexor);
        if (muxor is null)
            return null;
        var target = sig.MultiplexValue;
        var curDecoded = MessageFrameCodec.Decode(muxor, _bytes);
        var cur = (int)curDecoded.RawU;
        if (cur == target)
            return null;
        MessageFrameCodec.PackRawInteger(muxor, new BigInteger(target), _bytes);
        return target;
    }

    public TestMuxContext ComputeMuxContext()
    {
        var msg = Message;
        var muxor = msg?.Signals.FirstOrDefault(s => s.IsMultiplexor);
        if (msg is null || muxor is null)
            return new TestMuxContext { Muxor = null, MuxRaw = 0, MuxValues = new List<int>() };
        var raw = (int)MessageFrameCodec.Decode(muxor, _bytes).RawU;
        var values = msg.Signals.Where(s => s.IsMultiplexed)
            .Select(s => s.MultiplexValue).Distinct().OrderBy(v => v).ToList();
        return new TestMuxContext { Muxor = muxor, MuxRaw = raw, MuxValues = values };
    }

    public (List<KeyValuePair<long, string>> Items, string Source, DbcValueTable? Table) GetValueDescriptionInfo(DbcSignal sig)
    {
        if (sig.ValueDescriptions.Count > 0)
            return (sig.ValueDescriptions.ToList(), "local", null);
        var tableName = DbcModelHelper.ValueTableName(sig);
        var table = string.IsNullOrEmpty(tableName) ? null : Main.Document.FindValueTable(tableName);
        if (table is not null)
        {
            var list = table.Values.Select(p => new KeyValuePair<long, string>(p.Key, p.Value)).ToList();
            return (list, "table", table);
        }

        return (new List<KeyValuePair<long, string>>(), "none", null);
    }

    private int UsedBitsCount()
    {
        var msg = Message;
        if (msg is null)
            return 0;
        var set = new HashSet<int>();
        foreach (var sig in msg.Signals)
        {
            foreach (var bit in BitLayoutHelper.SignalBits(sig))
            {
                if (bit >= 0 && bit < TotalBits)
                    set.Add(bit);
            }
        }

        return set.Count;
    }

    public void RefreshAll()
    {
        if (_refreshing)
            return;
        _refreshing = true;
        _syncing = true;
        try
        {
            SyncFrame();
            SyncRows();
            var ctx = ComputeMuxContext();
            MuxBranchOptions.Clear();
            if (ctx.Muxor is not null)
            {
                if (!ctx.MuxValues.Contains(ctx.MuxRaw))
                {
                    MuxBranchOptions.Add(new MuxBranchOption
                    {
                        Value = ctx.MuxRaw,
                        Label = $"m{ctx.MuxRaw}（当前原始值）"
                    });
                }

                foreach (var v in ctx.MuxValues)
                {
                    var label = $"m{v}";
                    if (ctx.Muxor.ValueDescriptions.TryGetValue(v, out var vdLabel) && !string.IsNullOrEmpty(vdLabel))
                        label += " · " + vdLabel;
                    MuxBranchOptions.Add(new MuxBranchOption { Value = v, Label = label });
                }
            }

            var msg = Message;
            var selectedSig = msg?.Signals.FirstOrDefault(s => s.Name == Main.SelectedSignalName);
            var selectedBytes = new HashSet<int>();
            if (selectedSig is not null)
            {
                foreach (var bit in BitLayoutHelper.SignalBits(selectedSig))
                {
                    if (bit >= 0 && bit < TotalBits)
                        selectedBytes.Add(bit / 8);
                }
            }

            foreach (var b in Bytes)
            {
                b.IsInSelectedSignal = selectedBytes.Contains(b.Index);
                b.NotifyTextChanged();
            }

            foreach (var row in SignalRows)
                row.Refresh(ctx);

            OnPropertyChanged(nameof(SignalRows));
            OnPropertyChanged(nameof(MuxBranchOptions));
            OnPropertyChanged(nameof(DlcBadgeText));
            OnPropertyChanged(nameof(ByteGridColumns));
            OnPropertyChanged(nameof(HasBytes));
            OnPropertyChanged(nameof(SummarySubText));
            OnPropertyChanged(nameof(HasMuxor));
            OnPropertyChanged(nameof(MuxSignalName));
            OnPropertyChanged(nameof(MuxCurrentValueText));
            OnPropertyChanged(nameof(SelectedMuxBranchValue));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusTextDisplay));
            OnPropertyChanged(nameof(HasSignalRows));
            OnPropertyChanged(nameof(IsEmptySignals));
            OnPropertyChanged(nameof(TotalBits));
            OnPropertyChanged(nameof(Dlc));
        }
        finally
        {
            _syncing = false;
            _refreshing = false;
        }
    }
}
