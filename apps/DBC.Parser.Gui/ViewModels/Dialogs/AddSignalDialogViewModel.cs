using System.Globalization;
using System.Windows.Input;
using DBC.Parser.Gui.Comm;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public sealed class AddSignalDialogViewModel : DialogViewModelBase
{
    private readonly uint _messageId;
    private string _name;
    private int _startBit;
    private int _length;
    private string _byteOrder = "intel";
    private string _kind = "unsigned";
    private string _factorText = "1";
    private string _offsetText = "0";
    private string _minText = "0";
    private string _maxText = "0";
    private string _unit = string.Empty;

    public AddSignalDialogViewModel(MainViewModel main, uint messageId) : base(main)
    {
        _messageId = messageId;
        var msg = Message;
        var total = msg is null ? 0 : msg.Dlc * 8;
        var existing = msg?.Signals.Select(s => s.Name).ToList() ?? new List<string>();
        _name = DbcInputValidator.UniqueName(existing, "NewSignal");
        _length = Math.Min(8, Math.Max(1, total));
        var probe = new DbcSignal(_name) { StartBit = 0, Length = _length };
        var free = msg is null ? null : BitLayoutHelper.FindFreeStart(msg, probe, msg.Signals);
        _startBit = free ?? 0;
        ConfirmCommand = new RelayCommand(Confirm);
        CancelCommand = new RelayCommand(() => Main.CloseDialog(this));
    }

    public override DialogKind Kind => DialogKind.AddSignal;
    public override string IconKey => "signal";
    public override double Width => 560;
    public override double Height => 540;
    public override bool IsTargetValid => Message is not null;

    public DbcMessage? Message => Main.Document.FindMessage(_messageId);
    public override string Title => Message is null ? "Add Signal" : $"Add Signal - {Message.Name}";
    public int MaxStart => Math.Max(0, (Message?.Dlc ?? 0) * 8 - 1);
    public string Tip => Message is null
        ? string.Empty
        : $"Add signal to {Message.Name} [{DbcInputValidator.FormatId(Message.Id)}]. Other properties can be edited after creation.";

    public string Name
    {
        get => _name;
        set
        {
            var v = DbcInputValidator.SanitizeIdentifier(value);
            if (_name == v)
                return;
            _name = v;
            OnPropertyChanged();
        }
    }

    public string StartBitText
    {
        get => _startBit.ToString(CultureInfo.InvariantCulture);
        set
        {
            var v = DbcInputValidator.ClampInt(value, 0, MaxStart, _startBit);
            if (_startBit == v)
            {
                OnPropertyChanged();
                return;
            }

            _startBit = v;
            OnPropertyChanged();
        }
    }

    public string LengthText
    {
        get => _length.ToString(CultureInfo.InvariantCulture);
        set
        {
            var v = DbcInputValidator.ClampInt(value, 1, 64, _length);
            if (_length == v)
            {
                OnPropertyChanged();
                return;
            }

            _length = v;
            OnPropertyChanged();
        }
    }

    public string ByteOrder
    {
        get => _byteOrder;
        set
        {
            var v = value == "motorola" ? "motorola" : "intel";
            if (_byteOrder == v)
                return;
            _byteOrder = v;
            OnPropertyChanged();
        }
    }

    public string ValueKind
    {
        get => _kind;
        set
        {
            var v = value is "signed" or "unsigned" or "float" or "double" ? value : "unsigned";
            if (_kind == v)
                return;
            _kind = v;
            OnPropertyChanged();
        }
    }

    public string FactorText
    {
        get => _factorText;
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            _factorText = DbcInputValidator.FormatNumber(number);
            OnPropertyChanged();
        }
    }

    public string OffsetText
    {
        get => _offsetText;
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            _offsetText = DbcInputValidator.FormatNumber(number);
            OnPropertyChanged();
        }
    }

    public string MinText
    {
        get => _minText;
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            _minText = DbcInputValidator.FormatNumber(number);
            OnPropertyChanged();
        }
    }

    public string MaxText
    {
        get => _maxText;
        set
        {
            if (!DbcInputValidator.TryParseDouble(value, out var number))
            {
                OnPropertyChanged();
                return;
            }

            _maxText = DbcInputValidator.FormatNumber(number);
            OnPropertyChanged();
        }
    }

    public string Unit
    {
        get => _unit;
        set
        {
            if (_unit == value)
                return;
            _unit = value ?? string.Empty;
            OnPropertyChanged();
        }
    }

    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }

    private void Confirm()
    {
        var msg = Message;
        if (msg is null)
        {
            Main.CloseDialog(this);
            return;
        }

        var existing = msg.Signals.Select(s => s.Name).ToList();
        var name = DbcInputValidator.SanitizeIdentifier(_name);
        if (name.Length == 0)
            name = DbcInputValidator.UniqueName(existing, "NewSignal");
        if (existing.Contains(name))
            name = DbcInputValidator.UniqueName(existing, name);
        var total = Math.Max(0, msg.Dlc * 8);
        var length = DbcInputValidator.ClampInt(_length, 1, 64, 8);
        var startBit = DbcInputValidator.ClampInt(_startBit, 0, Math.Max(0, total - 1), 0);
        var kind = _kind switch
        {
            "float" => DbcValueType.Float,
            "double" => DbcValueType.Double,
            _ => DbcValueType.Integer
        };
        var signed = _kind == "signed";
        var signal = new DbcSignal(name)
        {
            StartBit = startBit,
            Length = length,
            ByteOrder = _byteOrder == "motorola" ? DbcByteOrder.BigEndian : DbcByteOrder.LittleEndian,
            ValueType = kind,
            IsSigned = signed,
            Factor = DbcInputValidator.TryParseDouble(_factorText, out var f) ? f : 1,
            Offset = DbcInputValidator.TryParseDouble(_offsetText, out var o) ? o : 0,
            Minimum = DbcInputValidator.TryParseDouble(_minText, out var mn) ? mn : 0,
            Maximum = DbcInputValidator.TryParseDouble(_maxText, out var mx) ? mx : 0,
            Unit = _unit ?? string.Empty
        };
        if (!string.IsNullOrEmpty(msg.Sender) && msg.Sender != "Vector__XXX")
            signal.Receivers.Add(msg.Sender);

        Main.PushUndo();
        msg.Signals.Add(signal);
        Main.CloseDialog(this);
        Main.SelectSignal(msg, signal);
        var hasMessageDialog = Main.Dialogs.OfType<MessageDialogViewModel>().Any(d => d.IsTargetValid && ReferenceEquals(d.Message, msg));
        if (hasMessageDialog && Main.MsgTab != MessageTab.Layout)
            Main.MsgTab = MessageTab.Signals;
        else if (!hasMessageDialog && Main.MsgTab != MessageTab.Layout)
            Main.Category = AppCategory.MessageSignals;
        else if (!hasMessageDialog)
            Main.Category = AppCategory.MessageSignals;
        Main.NotifyDocumentMutated(MutationKind.Structure);
        Main.AddLog("Edit", $"Signal '{name}' added to message '{msg.Name}' at {startBit}|{length}.");
        Main.ShowToast($"Signal {name} added ({startBit}|{length})", ToastKind.Success);
    }
}
