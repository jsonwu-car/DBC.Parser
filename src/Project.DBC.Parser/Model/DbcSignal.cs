using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcSignal : ModelBase
{
    private string _name;
    private int _startBit;
    private int _length;
    private DbcByteOrder _byteOrder = DbcByteOrder.LittleEndian;
    private bool _isSigned;
    private double _factor = 1.0;
    private double _offset;
    private double _minimum;
    private double _maximum;
    private string _unit = string.Empty;
    private string? _comment;
    private DbcMultiplexKind _multiplexKind;
    private int _multiplexValue;
    private DbcValueType _valueType = DbcValueType.Integer;

    public DbcSignal(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal name must not be empty.", nameof(name));
        _name = name;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int StartBit
    {
        get => _startBit;
        set => SetProperty(ref _startBit, value);
    }

    public int Length
    {
        get => _length;
        set => SetProperty(ref _length, value);
    }

    public DbcByteOrder ByteOrder
    {
        get => _byteOrder;
        set => SetProperty(ref _byteOrder, value);
    }

    public bool IsSigned
    {
        get => _isSigned;
        set => SetProperty(ref _isSigned, value);
    }

    public double Factor
    {
        get => _factor;
        set => SetProperty(ref _factor, value);
    }

    public double Offset
    {
        get => _offset;
        set => SetProperty(ref _offset, value);
    }

    public double Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    public double Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public DbcMultiplexKind MultiplexKind
    {
        get => _multiplexKind;
        set
        {
            if (!SetProperty(ref _multiplexKind, value))
                return;
            OnPropertyChanged(nameof(IsMultiplexor));
            OnPropertyChanged(nameof(IsMultiplexed));
        }
    }

    public int MultiplexValue
    {
        get => _multiplexValue;
        set => SetProperty(ref _multiplexValue, value);
    }

    public DbcValueType ValueType
    {
        get => _valueType;
        set => SetProperty(ref _valueType, value);
    }

    public List<string> Receivers { get; } = new();

    public SortedDictionary<long, string> ValueDescriptions { get; } = new();

    public DbcAttributeCollection Attributes { get; } = new();

    public bool IsMultiplexor => _multiplexKind == DbcMultiplexKind.Multiplexor;

    public bool IsMultiplexed => _multiplexKind == DbcMultiplexKind.Multiplexed;

    public double ToPhysical(double rawValue) => SignalValueCodec.RawToPhysical(rawValue, Factor, Offset);

    public double ToRaw(double physicalValue) => SignalValueCodec.PhysicalToRaw(physicalValue, Factor, Offset);

    public override string ToString() => $"{Name}({StartBit}|{Length})";
}
