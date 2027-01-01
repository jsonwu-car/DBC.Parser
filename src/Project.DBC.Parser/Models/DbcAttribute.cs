using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcAttribute : ModelBase
{
    private string _value;
    private bool _isQuoted;

    /// <summary>
    /// 创建 DBC 属性。 / Creates a DBC attribute.
    /// </summary>
    /// <param name="name">属性名称。 / Attribute name.</param>
    /// <param name="value">属性值文本。 / Attribute value text.</param>
    /// <param name="isQuoted">属性值是否带引号。 / Whether the value is quoted.</param>
    public DbcAttribute(string name, string value, bool isQuoted = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Attribute name must not be empty.", nameof(name));
        Name = name;
        _value = value ?? string.Empty;
        _isQuoted = isQuoted;
    }

    /// <summary>
    /// 属性名称。 / Gets the attribute name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 属性值文本。 / Gets or sets the attribute value text.
    /// </summary>
    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value ?? string.Empty);
    }

    /// <summary>
    /// 属性值是否带引号。 / Gets or sets whether the attribute value is quoted.
    /// </summary>
    public bool IsQuoted
    {
        get => _isQuoted;
        set => SetProperty(ref _isQuoted, value);
    }

    /// <summary>
    /// 返回 Name=Value 形式的字符串。 / Returns the attribute in Name=Value form.
    /// </summary>
    public override string ToString() => $"{Name}={Value}";
}

/// <summary>
/// 大小写不敏感的 DBC 属性集合。 / Represents a case-insensitive collection of DBC attributes.
/// </summary>
