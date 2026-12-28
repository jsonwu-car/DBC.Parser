namespace DBC.Parser.Model;

public sealed class DbcMessage
{
    public DbcMessage(uint id, string name, int dlc, string sender)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Message name must not be empty.", nameof(name));
        if (dlc < 0 || dlc > 64)
            throw new ArgumentOutOfRangeException(nameof(dlc), "DLC must be between 0 and 64.");
        Id = id;
        Name = name;
        Dlc = dlc;
        Sender = sender ?? string.Empty;
    }

    public uint Id { get; set; }

    public string Name { get; set; }

    public int Dlc { get; set; }

    public string Sender { get; set; }

    public string? Comment { get; set; }

    public List<DbcSignal> Signals { get; } = new();

    public List<string> Transmitters { get; } = new();

    public DbcAttributeCollection Attributes { get; } = new();

    public bool IsExtendedId => (Id & 0x80000000u) != 0;

    public DbcSignal? FindSignal(string name) =>
        Signals.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.Ordinal));

    public DbcSignal AddSignal(DbcSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        Signals.Add(signal);
        return signal;
    }

    public override string ToString() => $"{Name}(0x{Id:X})";
}
