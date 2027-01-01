namespace Project.DBC.Parser.Comm;

public enum DbcAttributeValueType
{
    /// <summary>
    /// 十进制整数。 / Decimal integer.
    /// </summary>
    Integer,

    /// <summary>
    /// 十六进制整数。 / Hexadecimal integer.
    /// </summary>
    Hex,

    /// <summary>
    /// 浮点数。 / Floating-point number.
    /// </summary>
    Float,

    /// <summary>
    /// 字符串。 / String.
    /// </summary>
    String,

    /// <summary>
    /// 枚举值。 / Enumeration.
    /// </summary>
    Enum
}

/// <summary>
/// 环境变量访问权限类型。 / Access type of a DBC environment variable.
/// </summary>
