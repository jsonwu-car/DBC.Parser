using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcNode : ModelBase
{
    private string _name;
    private string? _comment;

    /// <summary>
    /// 创建网络节点。 / Creates a network node.
    /// </summary>
    /// <param name="name">节点名称。 / Node name.</param>
    public DbcNode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Node name must not be empty.", nameof(name));
        _name = name;
    }

    /// <summary>
    /// 节点名称。 / Gets or sets the node name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 节点注释文本。 / Gets or sets the node comment.
    /// </summary>
    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    /// <summary>
    /// 节点级属性集合。 / Gets the node-level attributes.
    /// </summary>
    public DbcAttributeCollection Attributes { get; } = new();

    /// <summary>
    /// 返回节点名称。 / Returns the node name.
    /// </summary>
    public override string ToString() => Name;
}
