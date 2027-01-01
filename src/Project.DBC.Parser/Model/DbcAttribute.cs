using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcAttribute : ModelBase
{
    private string _value;
    private bool _isQuoted;

    public DbcAttribute(string name, string value, bool isQuoted = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Attribute name must not be empty.", nameof(name));
        Name = name;
        _value = value ?? string.Empty;
        _isQuoted = isQuoted;
    }

    public string Name { get; }

    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value ?? string.Empty);
    }

    public bool IsQuoted
    {
        get => _isQuoted;
        set => SetProperty(ref _isQuoted, value);
    }

    public override string ToString() => $"{Name}={Value}";
}

public sealed class DbcAttributeCollection : ModelBase, IEnumerable<DbcAttribute>, INotifyCollectionChanged
{
    private readonly SortedDictionary<string, DbcAttribute> _items =
        new(StringComparer.OrdinalIgnoreCase);

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public int Count => _items.Count;

    public DbcAttribute this[string name] => _items[name];

    public void Add(DbcAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        var existed = _items.ContainsKey(attribute.Name);
        _items[attribute.Name] = attribute;
        if (!existed)
            OnPropertyChanged(nameof(Count));
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public void Add(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    public void Set(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    public bool TryGet(string name, [NotNullWhen(true)] out DbcAttribute? attribute) =>
        _items.TryGetValue(name, out attribute);

    public bool Remove(string name)
    {
        if (!_items.Remove(name))
            return false;
        OnPropertyChanged(nameof(Count));
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        return true;
    }

    public IEnumerator<DbcAttribute> GetEnumerator() => _items.Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
