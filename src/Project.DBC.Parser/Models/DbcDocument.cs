using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcDocument : ModelBase
{
    private string _version = "1.0";
    private string? _comment;
    private DbcBitTiming? _bitTiming;

    /// <summary>
    /// DBC 格式版本。 / Gets or sets the DBC format version.
    /// </summary>
    public string Version
    {
        get => _version;
        set => SetProperty(ref _version, value);
    }

    /// <summary>
    /// 文档级注释（CM_）。 / Gets or sets the document-level comment (CM_).
    /// </summary>
    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    /// <summary>
    /// 位时序定义（BS_）。 / Gets or sets the bit-timing definition (BS_).
    /// </summary>
    public DbcBitTiming? BitTiming
    {
        get => _bitTiming;
        set => SetProperty(ref _bitTiming, value);
    }

    /// <summary>
    /// 新符号列表（NS_）。 / Gets the new-symbol list (NS_).
    /// </summary>
    public List<string> NewSymbols { get; } = new();

    /// <summary>
    /// 网络节点列表（BU_）。 / Gets the network nodes (BU_).
    /// </summary>
    public List<DbcNode> Nodes { get; } = new();

    /// <summary>
    /// 值表列表（VAL_TABLE_）。 / Gets the value tables (VAL_TABLE_).
    /// </summary>
    public List<DbcValueTable> ValueTables { get; } = new();

    /// <summary>
    /// 报文列表（BO_）。 / Gets the messages (BO_).
    /// </summary>
    public List<DbcMessage> Messages { get; } = new();

    /// <summary>
    /// 环境变量列表（EV_）。 / Gets the environment variables (EV_).
    /// </summary>
    public List<DbcEnvironmentVariable> EnvironmentVariables { get; } = new();

    /// <summary>
    /// 属性定义列表（BA_DEF_）。 / Gets the attribute definitions (BA_DEF_).
    /// </summary>
    public List<DbcAttributeDefinition> AttributeDefinitions { get; } = new();

    /// <summary>
    /// 信号组列表（SIG_GROUP_）。 / Gets the signal groups (SIG_GROUP_).
    /// </summary>
    public List<DbcSignalGroup> SignalGroups { get; } = new();

    /// <summary>
    /// 未识别的原始语句列表。 / Gets the unparsed raw statements.
    /// </summary>
    public List<string> UnknownStatements { get; } = new();

    /// <summary>
    /// 文档级属性集合。 / Gets the document-level attributes.
    /// </summary>
    public DbcAttributeCollection Attributes { get; } = new();

    /// <summary>
    /// 所有报文中的信号总数。 / Gets the total number of signals across all messages.
    /// </summary>
    public int SignalCount => Messages.Sum(m => m.Signals.Count);

    /// <summary>
    /// 按标识符查找报文。 / Finds a message by identifier.
    /// </summary>
    /// <param name="id">报文标识符。 / Message identifier.</param>
    public DbcMessage? FindMessage(uint id) => Messages.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// 按名称查找网络节点。 / Finds a network node by name.
    /// </summary>
    /// <param name="name">节点名称。 / Node name.</param>
    public DbcNode? FindNode(string name) =>
        Nodes.FirstOrDefault(n => string.Equals(n.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// 按名称查找值表。 / Finds a value table by name.
    /// </summary>
    /// <param name="name">值表名称。 / Value table name.</param>
    public DbcValueTable? FindValueTable(string name) =>
        ValueTables.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// 按名称查找环境变量。 / Finds an environment variable by name.
    /// </summary>
    /// <param name="name">环境变量名称。 / Environment variable name.</param>
    public DbcEnvironmentVariable? FindEnvironmentVariable(string name) =>
        EnvironmentVariables.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// 按名称查找属性定义。 / Finds an attribute definition by name.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    public DbcAttributeDefinition? FindAttributeDefinition(string name) =>
        AttributeDefinitions.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 枚举文档中的所有信号。 / Enumerates all signals in the document.
    /// </summary>
    public IEnumerable<DbcSignal> EnumerateSignals() => Messages.SelectMany(m => m.Signals);
}
