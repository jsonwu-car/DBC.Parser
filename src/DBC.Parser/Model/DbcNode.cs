namespace DBC.Parser.Model;

public sealed class DbcNode
{
    public DbcNode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Node name must not be empty.", nameof(name));
        Name = name;
    }

    public string Name { get; set; }

    public string? Comment { get; set; }

    public DbcAttributeCollection Attributes { get; } = new();

    public override string ToString() => Name;
}
