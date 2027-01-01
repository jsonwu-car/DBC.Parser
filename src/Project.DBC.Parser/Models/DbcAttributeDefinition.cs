using Project.Comm;
using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcAttributeDefinition : ModelBase
{
    private string _name;
    private DbcAttributeObjectType _objectType;
    private DbcAttributeValueType _valueType;
    private bool _isRelative;
    private double? _minimum;
    private double? _maximum;
    private string? _defaultValue;

    /// <summary>
    /// 创建 DBC 属性定义。 / Creates a DBC attribute definition.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    /// <param name="objectType">适用对象类型。 / Applicable object type.</param>
    /// <param name="valueType">属性值类型。 / Attribute value type.</param>
    public DbcAttributeDefinition(
        string name,
        DbcAttributeObjectType objectType,
        DbcAttributeValueType valueType)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Attribute name must not be empty.", nameof(name));
        _name = name;
        _objectType = objectType;
        _valueType = valueType;
    }

    /// <summary>
    /// 属性名称。 / Gets or sets the attribute name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// 属性适用的对象类型。 / Gets or sets the object type the attribute applies to.
    /// </summary>
    public DbcAttributeObjectType ObjectType
    {
        get => _objectType;
        set => SetProperty(ref _objectType, value);
    }

    /// <summary>
    /// 属性值的数据类型。 / Gets or sets the data type of the attribute value.
    /// </summary>
    public DbcAttributeValueType ValueType
    {
        get => _valueType;
        set => SetProperty(ref _valueType, value);
    }

    /// <summary>
    /// 属性是否相对于定义值。 / Gets or sets whether the attribute is relative to the default.
    /// </summary>
    public bool IsRelative
    {
        get => _isRelative;
        set => SetProperty(ref _isRelative, value);
    }

    /// <summary>
    /// 数值型属性的最小值。 / Gets or sets the minimum for numeric attributes.
    /// </summary>
    public double? Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    /// <summary>
    /// 数值型属性的最大值。 / Gets or sets the maximum for numeric attributes.
    /// </summary>
    public double? Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    /// <summary>
    /// 枚举型属性的可选值列表。 / Gets the allowed values for enum attributes.
    /// </summary>
    public List<string> EnumValues { get; } = new();

    /// <summary>
    /// 属性默认值文本。 / Gets or sets the default value text.
    /// </summary>
    public string? DefaultValue
    {
        get => _defaultValue;
        set => SetProperty(ref _defaultValue, value);
    }

    /// <summary>
    /// 返回属性定义的可读文本。 / Returns a readable representation of the definition.
    /// </summary>
    public override string ToString() => $"{Name}({ObjectType},{ValueType})";
}
