using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcValueTable : ModelBase
{
    private string _name;

    public DbcValueTable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Value table name must not be empty.", nameof(name));
        _name = name;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public SortedDictionary<long, string> Values { get; } = new();

    public override string ToString() => Name;
}
