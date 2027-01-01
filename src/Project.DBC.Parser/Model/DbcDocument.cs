using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcDocument : ModelBase
{
    private string _version = "1.0";
    private string? _comment;
    private DbcBitTiming? _bitTiming;

    public string Version
    {
        get => _version;
        set => SetProperty(ref _version, value);
    }

    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public DbcBitTiming? BitTiming
    {
        get => _bitTiming;
        set => SetProperty(ref _bitTiming, value);
    }

    public List<string> NewSymbols { get; } = new();

    public List<DbcNode> Nodes { get; } = new();

    public List<DbcValueTable> ValueTables { get; } = new();

    public List<DbcMessage> Messages { get; } = new();

    public List<DbcEnvironmentVariable> EnvironmentVariables { get; } = new();

    public List<DbcAttributeDefinition> AttributeDefinitions { get; } = new();

    public List<DbcSignalGroup> SignalGroups { get; } = new();

    public List<string> UnknownStatements { get; } = new();

    public DbcAttributeCollection Attributes { get; } = new();

    public int SignalCount => Messages.Sum(m => m.Signals.Count);

    public DbcMessage? FindMessage(uint id) => Messages.FirstOrDefault(m => m.Id == id);

    public DbcNode? FindNode(string name) =>
        Nodes.FirstOrDefault(n => string.Equals(n.Name, name, StringComparison.Ordinal));

    public DbcValueTable? FindValueTable(string name) =>
        ValueTables.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));

    public DbcEnvironmentVariable? FindEnvironmentVariable(string name) =>
        EnvironmentVariables.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));

    public DbcAttributeDefinition? FindAttributeDefinition(string name) =>
        AttributeDefinitions.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<DbcSignal> EnumerateSignals() => Messages.SelectMany(m => m.Signals);
}
