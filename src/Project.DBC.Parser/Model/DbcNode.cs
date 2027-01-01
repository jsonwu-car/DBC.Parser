using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcNode : ModelBase
{
    private string _name;
    private string? _comment;

    public DbcNode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Node name must not be empty.", nameof(name));
        _name = name;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public DbcAttributeCollection Attributes { get; } = new();

    public override string ToString() => Name;
}
