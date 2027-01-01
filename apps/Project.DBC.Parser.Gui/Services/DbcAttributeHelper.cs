using System.Globalization;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed record AttributeInfo(string Value, bool Explicit, DbcAttributeDefinition? Definition, string Raw, bool IsQuoted);

public static class DbcAttributeHelper
{
    public static DbcAttributeDefinition? FindDefinition(DbcDocument doc, string name) =>
        doc.AttributeDefinitions.FirstOrDefault(d =>
            string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

    public static string ResolveDisplay(DbcAttributeDefinition? definition, string? raw)
    {
        if (raw is null)
            return string.Empty;
        var value = raw;
        if (definition?.ValueType == DbcAttributeValueType.Enum
            && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            if (index >= 0 && index < definition.EnumValues.Count)
                return definition.EnumValues[(int)index];
        }

        return value;
    }

    public static string DefaultText(DbcAttributeDefinition? definition) =>
        definition is null ? string.Empty : ResolveDisplay(definition, definition.DefaultValue);

    public static AttributeInfo GetInfo(DbcDocument doc, DbcAttributeCollection attrs, string name)
    {
        var definition = FindDefinition(doc, name);
        var has = attrs.TryGet(name, out var attribute);
        var raw = has
            ? attribute!.Value
            : definition?.DefaultValue ?? string.Empty;
        var value = ResolveDisplay(definition, raw);
        return new AttributeInfo(value, has, definition, raw, has && attribute!.IsQuoted);
    }

    public static AttributeInfo GetInfo(DbcDocument doc, DbcAttributeCollection attrs, DbcAttributeDefinition definition) =>
        GetInfo(doc, attrs, definition.Name);

    public static string ValueText(DbcDocument doc, DbcAttributeCollection attrs, string name, bool showDefaults)
    {
        var info = GetInfo(doc, attrs, name);
        var star = !info.Explicit && showDefaults ? " *" : string.Empty;
        return $"{(string.IsNullOrEmpty(info.Value) ? "—" : info.Value)}{star}";
    }

    public static string ColumnText(DbcDocument doc, DbcAttributeCollection attrs, string name, bool showDefaults)
    {
        if (!attrs.TryGet(name, out var attribute))
        {
            var def = FindDefinition(doc, name);
            if (def is null)
                return "—";
            var defaultLabel = DefaultText(def);
            if (string.IsNullOrEmpty(defaultLabel))
                return "—";
            return $"{defaultLabel}{(showDefaults ? " *" : string.Empty)}";
        }

        var info = GetInfo(doc, attrs, name);
        if (string.IsNullOrEmpty(info.Value))
            return "—";
        return $"{info.Value}{(!info.Explicit && showDefaults ? " *" : string.Empty)}";
    }

    public static string GetRaw(DbcDocument doc, DbcAttributeCollection attrs, string name)
    {
        var info = GetInfo(doc, attrs, name);
        return info.Explicit ? info.Raw : string.Empty;
    }

    public static string? NormalizeForStore(DbcAttributeDefinition? definition, string? rawInput, out bool quoted)
    {
        quoted = false;
        var raw = (rawInput ?? string.Empty).Trim();
        if (raw.Length == 0)
            return null;
        var type = definition?.ValueType ?? DbcAttributeValueType.String;
        switch (type)
        {
            case DbcAttributeValueType.Integer:
            case DbcAttributeValueType.Float:
                if (!DbcInputValidator.TryParseDouble(raw, out var number))
                    return null;
                return type == DbcAttributeValueType.Integer
                    ? ((long)Math.Truncate(number)).ToString(CultureInfo.InvariantCulture)
                    : DbcInputValidator.FormatNumberFixed(number);
            case DbcAttributeValueType.Hex:
            {
                if (raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    if (!uint.TryParse(raw.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex))
                        return null;
                    return "0x" + hex.ToString("X", CultureInfo.InvariantCulture);
                }

                if (!DbcInputValidator.TryParseDouble(raw, out var hexNumber))
                    return null;
                var value = unchecked((uint)(long)Math.Truncate(hexNumber));
                return "0x" + value.ToString("X", CultureInfo.InvariantCulture);
            }
            case DbcAttributeValueType.Enum:
            {
                if (definition is not null)
                {
                    var idx = definition.EnumValues.FindIndex(v => string.Equals(v, raw, StringComparison.Ordinal));
                    if (idx >= 0)
                        return idx.ToString(CultureInfo.InvariantCulture);
                }

                quoted = true;
                return raw;
            }
            case DbcAttributeValueType.String:
            default:
                quoted = true;
                return raw;
        }
    }

    public static AttributeEditorKind EditorKind(DbcAttributeDefinition? definition)
    {
        return definition?.ValueType switch
        {
            DbcAttributeValueType.Integer or DbcAttributeValueType.Float or DbcAttributeValueType.Hex => AttributeEditorKind.Number,
            DbcAttributeValueType.Enum => AttributeEditorKind.Enum,
            _ => AttributeEditorKind.Text
        };
    }

    public static string ValueTypeToken(DbcAttributeValueType valueType) => valueType switch
    {
        DbcAttributeValueType.Integer => "INT",
        DbcAttributeValueType.Hex => "HEX",
        DbcAttributeValueType.Float => "FLOAT",
        DbcAttributeValueType.String => "STRING",
        DbcAttributeValueType.Enum => "ENUM",
        _ => "STRING"
    };

    public static string ObjectTypeToken(DbcAttributeObjectType type) => type switch
    {
        DbcAttributeObjectType.Network => "Network",
        DbcAttributeObjectType.Node => "Node",
        DbcAttributeObjectType.Message => "Message",
        DbcAttributeObjectType.Signal => "Signal",
        DbcAttributeObjectType.EnvironmentVariable => "Env",
        DbcAttributeObjectType.NodeToMessage => "NodeToMessage",
        DbcAttributeObjectType.NodeToSignal => "NodeToSignal",
        DbcAttributeObjectType.NodeToEnvironmentVariable => "NodeToEnvironmentVariable",
        _ => "Network"
    };

    public static DbcAttributeObjectType ParseObjectType(string token) => token switch
    {
        "Node" => DbcAttributeObjectType.Node,
        "Message" => DbcAttributeObjectType.Message,
        "Signal" => DbcAttributeObjectType.Signal,
        "Env" => DbcAttributeObjectType.EnvironmentVariable,
        _ => DbcAttributeObjectType.Network
    };

    public static DbcAttributeValueType ParseValueType(string token) => token.ToUpperInvariant() switch
    {
        "INT" => DbcAttributeValueType.Integer,
        "FLOAT" => DbcAttributeValueType.Float,
        "HEX" => DbcAttributeValueType.Hex,
        "ENUM" => DbcAttributeValueType.Enum,
        _ => DbcAttributeValueType.String
    };
}
