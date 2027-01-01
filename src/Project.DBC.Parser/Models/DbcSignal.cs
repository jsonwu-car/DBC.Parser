using Project.Comm;
using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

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

    /// <summary>
    /// 创建 CAN 信号。 / Creates a CAN signal.
    /// </summary>
    /// <param name="name">信号名称。 / Signal name.</param>
    public DbcSignal(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal name must not be empty.", nameof(name));
        _name = name;
    }

    /// <summary>
    /// 信号名称。 / Gets or sets the signal name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 信号起始位。 / Gets or sets the signal starting bit.
    /// </summary>
    public int StartBit
    {
        get => _startBit;
        set => SetProperty(ref _startBit, value);
    }

    /// <summary>
    /// 信号位长度。 / Gets or sets the signal bit length.
    /// </summary>
    public int Length
    {
        get => _length;
        set => SetProperty(ref _length, value);
    }

    /// <summary>
    /// 字节序。 / Gets or sets the byte order.
    /// </summary>
    public DbcByteOrder ByteOrder
    {
        get => _byteOrder;
        set => SetProperty(ref _byteOrder, value);
    }

    /// <summary>
    /// 是否有符号。 / Gets or sets whether the signal is signed.
    /// </summary>
    public bool IsSigned
    {
        get => _isSigned;
        set => SetProperty(ref _isSigned, value);
    }

    /// <summary>
    /// 原始值到物理值的换算因子。 / Gets or sets the factor from raw to physical values.
    /// </summary>
    public double Factor
    {
        get => _factor;
        set => SetProperty(ref _factor, value);
    }

    /// <summary>
    /// 原始值到物理值的偏移量。 / Gets or sets the offset from raw to physical values.
    /// </summary>
    public double Offset
    {
        get => _offset;
        set => SetProperty(ref _offset, value);
    }

    /// <summary>
    /// 物理最小值。 / Gets or sets the minimum physical value.
    /// </summary>
    public double Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    /// <summary>
    /// 物理最大值。 / Gets or sets the maximum physical value.
    /// </summary>
    public double Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    /// <summary>
    /// 物理值单位。 / Gets or sets the physical unit.
    /// </summary>
    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    /// <summary>
    /// 信号注释文本。 / Gets or sets the signal comment.
    /// </summary>
    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    /// <summary>
    /// 复用类型。 / Gets or sets the multiplexing kind.
    /// </summary>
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

    /// <summary>
    /// 复用值。 / Gets or sets the multiplex value.
    /// </summary>
    public int MultiplexValue
    {
        get => _multiplexValue;
        set => SetProperty(ref _multiplexValue, value);
    }

    /// <summary>
    /// 信号值类型。 / Gets or sets the signal value type.
    /// </summary>
    public DbcValueType ValueType
    {
        get => _valueType;
        set => SetProperty(ref _valueType, value);
    }

    /// <summary>
    /// 接收节点名称列表。 / Gets the receiver node names.
    /// </summary>
    public List<string> Receivers { get; } = new();

    /// <summary>
    /// 原始值到文本描述的映射（VAL_）。 / Gets the mapping from raw values to text descriptions (VAL_).
    /// </summary>
    public SortedDictionary<long, string> ValueDescriptions { get; } = new();

    /// <summary>
    /// 信号级属性集合。 / Gets the signal-level attributes.
    /// </summary>
    public DbcAttributeCollection Attributes { get; } = new();

    /// <summary>
    /// 是否为复用器信号。 / Gets whether the signal is a multiplexor.
    /// </summary>
    public bool IsMultiplexor => _multiplexKind == DbcMultiplexKind.Multiplexor;

    /// <summary>
    /// 是否为被复用信号。 / Gets whether the signal is multiplexed.
    /// </summary>
    public bool IsMultiplexed => _multiplexKind == DbcMultiplexKind.Multiplexed;

    /// <summary>
    /// 将原始值转换为物理值。 / Converts a raw value to a physical value.
    /// </summary>
    public double ToPhysical(double rawValue) => SignalValueCodec.RawToPhysical(rawValue, Factor, Offset);

    /// <summary>
    /// 将物理值转换为原始值。 / Converts a physical value to a raw value.
    /// </summary>
    public double ToRaw(double physicalValue) => SignalValueCodec.PhysicalToRaw(physicalValue, Factor, Offset);

    /// <summary>
    /// 返回信号名称及起始位和长度。 / Returns the signal name with starting bit and length.
    /// </summary>
    public override string ToString() => $"{Name}({StartBit}|{Length})";
}
