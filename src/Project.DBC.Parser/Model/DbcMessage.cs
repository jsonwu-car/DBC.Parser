using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcMessage : ModelBase
{
    private uint _id;
    private string _name;
    private int _dlc;
    private string _sender;
    private string? _comment;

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

    public uint Id
    {
        get => _id;
        set
        {
            if (SetProperty(ref _id, value))
                OnPropertyChanged(nameof(IsExtendedId));
        }
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int Dlc
    {
        get => _dlc;
        set => SetProperty(ref _dlc, value);
    }

    public string Sender
    {
        get => _sender;
        set => SetProperty(ref _sender, value);
    }

    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public List<DbcSignal> Signals { get; } = new();

    public List<string> Transmitters { get; } = new();

    public DbcAttributeCollection Attributes { get; } = new();

    public bool IsExtendedId => (_id & 0x80000000u) != 0;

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
