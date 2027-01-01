using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcValueTable : ModelBase
{
    private string _name;

    /// <summary>
    /// 创建值表。 / Creates a value table.
    /// </summary>
    /// <param name="name">值表名称。 / Value table name.</param>
    public DbcValueTable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Value table name must not be empty.", nameof(name));
        _name = name;
    }

    /// <summary>
    /// 值表名称。 / Gets or sets the value table name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 原始值到文本标签的映射。 / Gets the mapping from raw values to text labels.
    /// </summary>
    public SortedDictionary<long, string> Values { get; } = new();

    /// <summary>
    /// 返回值表名称。 / Returns the value table name.
    /// </summary>
    public override string ToString() => Name;
}
