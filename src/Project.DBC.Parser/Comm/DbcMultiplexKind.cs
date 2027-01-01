namespace Project.DBC.Parser.Comm;

public enum DbcMultiplexKind
{
    /// <summary>
    /// 非复用信号。 / Not multiplexed.
    /// </summary>
    None = 0,

    /// <summary>
    /// 复用器信号（M）。 / Multiplexor signal (M).
    /// </summary>
    Multiplexor = 1,

    /// <summary>
    /// 被复用信号（mN）。 / Multiplexed signal (mN).
    /// </summary>
    Multiplexed = 2
}

/// <summary>
/// DBC 属性适用的对象类型。 / Object types that a DBC attribute applies to.
/// </summary>
