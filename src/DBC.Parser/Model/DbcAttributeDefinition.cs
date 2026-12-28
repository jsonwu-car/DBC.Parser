namespace DBC.Parser.Model;

public sealed class DbcAttributeDefinition
{
    public DbcAttributeDefinition(
        string name,
        DbcAttributeObjectType objectType,
        DbcAttributeValueType valueType)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Attribute name must not be empty.", nameof(name));
        Name = name;
        ObjectType = objectType;
        ValueType = valueType;
    }

    public string Name { get; set; }

    public DbcAttributeObjectType ObjectType { get; set; }

    public DbcAttributeValueType ValueType { get; set; }

    public bool IsRelative { get; set; }

    public double? Minimum { get; set; }

    public double? Maximum { get; set; }

    public List<string> EnumValues { get; } = new();

    public string? DefaultValue { get; set; }

    public override string ToString() => $"{Name}({ObjectType},{ValueType})";
}
