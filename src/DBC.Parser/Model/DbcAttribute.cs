using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DBC.Parser.Model;

public sealed class DbcAttribute
{
    public DbcAttribute(string name, string value, bool isQuoted = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Attribute name must not be empty.", nameof(name));
        Name = name;
        Value = value ?? string.Empty;
        IsQuoted = isQuoted;
    }

    public string Name { get; }

    public string Value { get; set; }

    public bool IsQuoted { get; set; }

    public override string ToString() => $"{Name}={Value}";
}

public sealed class DbcAttributeCollection : IEnumerable<DbcAttribute>
{
    private readonly SortedDictionary<string, DbcAttribute> _items =
        new(StringComparer.OrdinalIgnoreCase);

    public int Count => _items.Count;

    public DbcAttribute this[string name] => _items[name];

    public void Add(DbcAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        _items[attribute.Name] = attribute;
    }

    public void Add(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    public void Set(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    public bool TryGet(string name, [NotNullWhen(true)] out DbcAttribute? attribute) =>
        _items.TryGetValue(name, out attribute);

    public bool Remove(string name) => _items.Remove(name);

    public IEnumerator<DbcAttribute> GetEnumerator() => _items.Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
