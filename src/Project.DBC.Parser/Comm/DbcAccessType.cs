namespace Project.DBC.Parser.Comm;

public enum DbcAccessType
{
    /// <summary>
    /// 无限制访问。 / Unrestricted access.
    /// </summary>
    Unrestricted = 0,

    /// <summary>
    /// 只写访问。 / Write-only access.
    /// </summary>
    Write = 2,

    /// <summary>
    /// 读写访问。 / Read-write access.
    /// </summary>
    ReadWrite = 3,

    /// <summary>
    /// 只读访问。 / Read-only access.
    /// </summary>
    Read = 8001
}

/// <summary>
/// 环境变量数据类型。 / Data type of a DBC environment variable.
/// </summary>
