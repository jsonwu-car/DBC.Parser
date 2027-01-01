using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcSignalGroup : ModelBase
{
    private uint _messageId;
    private string _name;
    private int _repetitions;

    /// <summary>
    /// 创建信号组。 / Creates a signal group.
    /// </summary>
    /// <param name="messageId">所属报文标识符。 / Owning message identifier.</param>
    /// <param name="name">信号组名称。 / Signal group name.</param>
    /// <param name="repetitions">重复次数。 / Repetition count.</param>
    public DbcSignalGroup(uint messageId, string name, int repetitions = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal group name must not be empty.", nameof(name));
        _messageId = messageId;
        _name = name;
        _repetitions = repetitions;
    }

    /// <summary>
    /// 所属报文的标识符。 / Gets or sets the identifier of the owning message.
    /// </summary>
    public uint MessageId
    {
        get => _messageId;
        set => SetProperty(ref _messageId, value);
    }

    /// <summary>
    /// 信号组名称。 / Gets or sets the signal group name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 信号组重复次数。 / Gets or sets the repetition count of the signal group.
    /// </summary>
    public int Repetitions
    {
        get => _repetitions;
        set => SetProperty(ref _repetitions, value);
    }

    /// <summary>
    /// 组内信号名称列表。 / Gets the names of signals in the group.
    /// </summary>
    public List<string> Signals { get; } = new();

    /// <summary>
    /// 返回信号组名称。 / Returns the signal group name.
    /// </summary>
    public override string ToString() => Name;
}
