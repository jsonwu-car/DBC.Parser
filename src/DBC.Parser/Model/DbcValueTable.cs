namespace DBC.Parser.Model;

public sealed class DbcValueTable
{
    public DbcValueTable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Value table name must not be empty.", nameof(name));
        Name = name;
    }

    public string Name { get; set; }

    public SortedDictionary<long, string> Values { get; } = new();

    public override string ToString() => Name;
}
