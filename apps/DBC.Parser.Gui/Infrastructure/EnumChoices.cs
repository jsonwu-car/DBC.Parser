using DBC.Parser.Model;

namespace DBC.Parser.Gui;

public static class EnumChoices
{
    public static IReadOnlyList<DbcByteOrder> ByteOrders { get; } =
        Enum.GetValues<DbcByteOrder>();

    public static IReadOnlyList<DbcValueType> ValueTypes { get; } =
        Enum.GetValues<DbcValueType>();

    public static IReadOnlyList<DbcMultiplexKind> MultiplexKinds { get; } =
        Enum.GetValues<DbcMultiplexKind>();

    public static IReadOnlyList<DbcAttributeObjectType> AttributeObjectTypes { get; } =
        Enum.GetValues<DbcAttributeObjectType>();

    public static IReadOnlyList<DbcAttributeValueType> AttributeValueTypes { get; } =
        Enum.GetValues<DbcAttributeValueType>();

    public static IReadOnlyList<DbcAccessType> AccessTypes { get; } =
        Enum.GetValues<DbcAccessType>();

    public static IReadOnlyList<DbcEnvironmentVariableType> EnvironmentVariableTypes { get; } =
        Enum.GetValues<DbcEnvironmentVariableType>();
}
