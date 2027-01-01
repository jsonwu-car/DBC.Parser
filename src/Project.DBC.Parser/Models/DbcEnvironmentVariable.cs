using Project.Comm;
using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcEnvironmentVariable : ModelBase
{
    private string _name;
    private DbcEnvironmentVariableType _type;
    private double _minimum;
    private double _maximum;
    private string _unit = string.Empty;
    private double _initialValue;
    private int _index;
    private DbcAccessType _access = DbcAccessType.Unrestricted;
    private string? _comment;

    /// <summary>
    /// 创建环境变量。 / Creates an environment variable.
    /// </summary>
    /// <param name="name">环境变量名称。 / Environment variable name.</param>
    public DbcEnvironmentVariable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Environment variable name must not be empty.", nameof(name));
        _name = name;
    }

    /// <summary>
    /// 环境变量名称。 / Gets or sets the environment variable name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 环境变量数据类型。 / Gets or sets the environment variable data type.
    /// </summary>
    public DbcEnvironmentVariableType Type
    {
        get => _type;
        set => SetProperty(ref _type, value);
    }

    /// <summary>
    /// 最小值。 / Gets or sets the minimum value.
    /// </summary>
    public double Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    /// <summary>
    /// 最大值。 / Gets or sets the maximum value.
    /// </summary>
    public double Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    /// <summary>
    /// 单位。 / Gets or sets the unit.
    /// </summary>
    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    /// <summary>
    /// 初始值。 / Gets or sets the initial value.
    /// </summary>
    public double InitialValue
    {
        get => _initialValue;
        set => SetProperty(ref _initialValue, value);
    }

    /// <summary>
    /// 环境变量索引。 / Gets or sets the environment variable index.
    /// </summary>
    public int Index
    {
        get => _index;
        set => SetProperty(ref _index, value);
    }

    /// <summary>
    /// 访问权限类型。 / Gets or sets the access type.
    /// </summary>
    public DbcAccessType Access
    {
        get => _access;
        set => SetProperty(ref _access, value);
    }

    /// <summary>
    /// 可访问该变量的节点名称列表。 / Gets the names of nodes that may access the variable.
    /// </summary>
    public List<string> AccessNodes { get; } = new();

    /// <summary>
    /// 注释文本。 / Gets or sets the comment text.
    /// </summary>
    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    /// <summary>
    /// 环境变量级属性集合。 / Gets the environment-variable attributes.
    /// </summary>
    public DbcAttributeCollection Attributes { get; } = new();

    /// <summary>
    /// 返回环境变量名称。 / Returns the environment variable name.
    /// </summary>
    public override string ToString() => Name;
}
