using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcAttributeDefinition : ModelBase
{
    private string _name;
    private DbcAttributeObjectType _objectType;
    private DbcAttributeValueType _valueType;
    private bool _isRelative;
    private double? _minimum;
    private double? _maximum;
    private string? _defaultValue;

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

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public DbcAttributeObjectType ObjectType
    {
        get => _objectType;
        set => SetProperty(ref _objectType, value);
    }

    public DbcAttributeValueType ValueType
    {
        get => _valueType;
        set => SetProperty(ref _valueType, value);
    }

    public bool IsRelative
    {
        get => _isRelative;
        set => SetProperty(ref _isRelative, value);
    }

    public double? Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    public double? Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    public List<string> EnumValues { get; } = new();

    public string? DefaultValue
    {
        get => _defaultValue;
        set => SetProperty(ref _defaultValue, value);
    }

    public override string ToString() => $"{Name}({ObjectType},{ValueType})";
}
