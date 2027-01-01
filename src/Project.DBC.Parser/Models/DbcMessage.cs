using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcMessage : ModelBase
{
    private uint _id;
    private string _name;
    private int _dlc;
    private string _sender;
    private string? _comment;

    /// <summary>
    /// 创建 CAN 报文。 / Creates a CAN message.
    /// </summary>
    /// <param name="id">报文标识符。 / Message identifier.</param>
    /// <param name="name">报文名称。 / Message name.</param>
    /// <param name="dlc">数据长度码（字节数）。 / Data length code in bytes.</param>
    /// <param name="sender">发送节点名称。 / Sending node name.</param>
    public DbcMessage(uint id, string name, int dlc, string sender)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Message name must not be empty.", nameof(name));
        if (dlc < 0 || dlc > 64)
            throw new ArgumentOutOfRangeException(nameof(dlc), "DLC must be between 0 and 64.");
        _id = id;
        _name = name;
        _dlc = dlc;
        _sender = sender ?? string.Empty;
    }

    /// <summary>
    /// 报文标识符，包含扩展帧标志位。 / Gets or sets the message identifier, including the extended-frame flag.
    /// </summary>
    public uint Id
    {
        get => _id;
        set
        {
            if (SetProperty(ref _id, value))
                OnPropertyChanged(nameof(IsExtendedId));
        }
    }

    /// <summary>
    /// 报文名称。 / Gets or sets the message name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 数据长度码（字节数）。 / Gets or sets the data length code in bytes.
    /// </summary>
    public int Dlc
    {
        get => _dlc;
        set => SetProperty(ref _dlc, value);
    }

    /// <summary>
    /// 发送节点名称。 / Gets or sets the sending node name.
    /// </summary>
    public string Sender
    {
        get => _sender;
        set => SetProperty(ref _sender, value);
    }

    /// <summary>
    /// 报文注释文本。 / Gets or sets the message comment.
    /// </summary>
    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    /// <summary>
    /// 报文包含的信号列表。 / Gets the signals contained in the message.
    /// </summary>
    public List<DbcSignal> Signals { get; } = new();

    /// <summary>
    /// 报文发送节点列表（BO_TX_BU_）。 / Gets the message transmitters (BO_TX_BU_).
    /// </summary>
    public List<string> Transmitters { get; } = new();

    /// <summary>
    /// 报文级属性集合。 / Gets the message-level attributes.
    /// </summary>
    public DbcAttributeCollection Attributes { get; } = new();

    /// <summary>
    /// 是否为扩展帧标识符。 / Gets whether the message uses an extended identifier.
    /// </summary>
    public bool IsExtendedId => (_id & 0x80000000u) != 0;

    /// <summary>
    /// 按名称查找信号。 / Finds a signal by name.
    /// </summary>
    /// <param name="name">信号名称。 / Signal name.</param>
    public DbcSignal? FindSignal(string name) =>
        Signals.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// 向报文添加信号。 / Adds a signal to the message.
    /// </summary>
    /// <param name="signal">要添加的信号。 / The signal to add.</param>
    public DbcSignal AddSignal(DbcSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        Signals.Add(signal);
        return signal;
    }

    /// <summary>
    /// 返回报文名称和十六进制标识符。 / Returns the message name and hexadecimal identifier.
    /// </summary>
    public override string ToString() => $"{Name}(0x{Id:X})";
}
