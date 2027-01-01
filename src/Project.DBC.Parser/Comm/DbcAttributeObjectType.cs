namespace Project.DBC.Parser.Comm;

public enum DbcAttributeObjectType
{
    /// <summary>
    /// 网络级对象。 / Network-level object.
    /// </summary>
    Network,

    /// <summary>
    /// 节点对象。 / Node object.
    /// </summary>
    Node,

    /// <summary>
    /// 报文对象。 / Message object.
    /// </summary>
    Message,

    /// <summary>
    /// 信号对象。 / Signal object.
    /// </summary>
    Signal,

    /// <summary>
    /// 环境变量对象。 / Environment variable object.
    /// </summary>
    EnvironmentVariable,

    /// <summary>
    /// 节点到报文的关联。 / Node-to-message relation.
    /// </summary>
    NodeToMessage,

    /// <summary>
    /// 节点到信号的关联。 / Node-to-signal relation.
    /// </summary>
    NodeToSignal,

    /// <summary>
    /// 节点到环境变量的关联。 / Node-to-environment-variable relation.
    /// </summary>
    NodeToEnvironmentVariable
}

/// <summary>
/// DBC 属性值的数据类型。 / Data type of a DBC attribute value.
/// </summary>
