using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcSignalGroup : ModelBase
{
    private uint _messageId;
    private string _name;
    private int _repetitions;

    public DbcSignalGroup(uint messageId, string name, int repetitions = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal group name must not be empty.", nameof(name));
        _messageId = messageId;
        _name = name;
        _repetitions = repetitions;
    }

    public uint MessageId
    {
        get => _messageId;
        set => SetProperty(ref _messageId, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int Repetitions
    {
        get => _repetitions;
        set => SetProperty(ref _repetitions, value);
    }

    public List<string> Signals { get; } = new();

    public override string ToString() => Name;
}
