namespace DBC.Parser.Model;

public sealed class DbcSignalGroup
{
    public DbcSignalGroup(uint messageId, string name, int repetitions = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal group name must not be empty.", nameof(name));
        MessageId = messageId;
        Name = name;
        Repetitions = repetitions;
    }

    public uint MessageId { get; set; }

    public string Name { get; set; }

    public int Repetitions { get; set; }

    public List<string> Signals { get; } = new();

    public override string ToString() => Name;
}
