using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcAttributeCollection : ModelBase, IEnumerable<DbcAttribute>, INotifyCollectionChanged
{
    private readonly SortedDictionary<string, DbcAttribute> _items =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 集合内容变化时触发。 / Occurs when the collection changes.
    /// </summary>
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <summary>
    /// 属性数量。 / Gets the number of attributes.
    /// </summary>
    public int Count => _items.Count;

    /// <summary>
    /// 按名称获取属性。 / Gets the attribute with the specified name.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    public DbcAttribute this[string name] => _items[name];

    /// <summary>
    /// 添加或替换属性。 / Adds or replaces an attribute.
    /// </summary>
    /// <param name="attribute">要添加的属性。 / The attribute to add.</param>
    public void Add(DbcAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        var existed = _items.ContainsKey(attribute.Name);
        _items[attribute.Name] = attribute;
        if (!existed)
            OnPropertyChanged(nameof(Count));
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>
    /// 按名称和值添加或替换属性。 / Adds or replaces an attribute by name and value.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    /// <param name="value">属性值文本。 / Attribute value text.</param>
    /// <param name="isQuoted">属性值是否带引号。 / Whether the value is quoted.</param>
    public void Add(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    /// <summary>
    /// 设置属性值，存在则替换。 / Sets an attribute value, replacing any existing entry.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    /// <param name="value">属性值文本。 / Attribute value text.</param>
    /// <param name="isQuoted">属性值是否带引号。 / Whether the value is quoted.</param>
    public void Set(string name, string value, bool isQuoted = false) =>
        Add(new DbcAttribute(name, value, isQuoted));

    /// <summary>
    /// 尝试按名称获取属性。 / Tries to get an attribute by name.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    /// <param name="attribute">找到的属性。 / The attribute if found.</param>
    public bool TryGet(string name, [NotNullWhen(true)] out DbcAttribute? attribute) =>
        _items.TryGetValue(name, out attribute);

    /// <summary>
    /// 按名称移除属性。 / Removes an attribute by name.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    public bool Remove(string name)
    {
        if (!_items.Remove(name))
            return false;
        OnPropertyChanged(nameof(Count));
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        return true;
    }

    /// <summary>
    /// 返回属性枚举器。 / Returns an enumerator over the attributes.
    /// </summary>
    public IEnumerator<DbcAttribute> GetEnumerator() => _items.Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
