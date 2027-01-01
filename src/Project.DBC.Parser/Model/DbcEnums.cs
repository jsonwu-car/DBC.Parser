namespace Project.DBC.Parser.Model;

public enum DbcByteOrder
{
    BigEndian = 0,
    LittleEndian = 1
}

public enum DbcValueType
{
    Integer = 0,
    Float = 1,
    Double = 2
}

public enum DbcMultiplexKind
{
    None = 0,
    Multiplexor = 1,
    Multiplexed = 2
}

public enum DbcAttributeObjectType
{
    Network,
    Node,
    Message,
    Signal,
    EnvironmentVariable,
    NodeToMessage,
    NodeToSignal,
    NodeToEnvironmentVariable
}

public enum DbcAttributeValueType
{
    Integer,
    Hex,
    Float,
    String,
    Enum
}

public enum DbcAccessType
{
    Unrestricted = 0,
    Write = 2,
    ReadWrite = 3,
    Read = 8001
}

public enum DbcEnvironmentVariableType
{
    Integer = 0,
    Float = 1
}
