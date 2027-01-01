using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class AttributeDefinitionStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?:(?<object>BU_BO_REL_|BU_SG_REL_|BU_EV_REL_|BU_|BO_|SG_|EV_)\s+)?" +
        @"\s*""(?<name>(?:[^""\\]|\\.)*)""\s+" +
        @"(?<type>INT|HEX|FLOAT|STRING|ENUM)\s*(?<rest>.*?)\s*;?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex QuotedValuePattern = new(
        @"""((?:[^""\\]|\\.)*)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "BA_DEF_ statement has an unexpected format.");
            return;
        }

        var isRelative = statement.Keyword.EndsWith("_REL_", StringComparison.OrdinalIgnoreCase);
        var objectToken = match.Groups["object"].Value;
        if (isRelative && objectToken.Length == 0)
        {
            context.Error(statement, "BA_DEF_REL_ statement must specify an object type.");
            return;
        }

        var objectType = ParseObjectType(objectToken);
        if (objectType == null)
        {
            context.Error(statement, $"Unknown attribute object type '{objectToken}'.");
            return;
        }

        var valueType = match.Groups["type"].Value.ToUpperInvariant() switch
        {
            "INT" => DbcAttributeValueType.Integer,
            "HEX" => DbcAttributeValueType.Hex,
            "FLOAT" => DbcAttributeValueType.Float,
            "STRING" => DbcAttributeValueType.String,
            "ENUM" => DbcAttributeValueType.Enum,
            _ => (DbcAttributeValueType?)null
        };

        if (valueType == null)
        {
            context.Error(statement, "BA_DEF_ statement contains an unknown value type.");
            return;
        }

        var definition = new DbcAttributeDefinition(
            DbcText.Unescape(match.Groups["name"].Value),
            objectType.Value,
            valueType.Value)
        {
            IsRelative = isRelative
        };

        var rest = match.Groups["rest"].Value.Trim();
        switch (valueType.Value)
        {
            case DbcAttributeValueType.Integer:
            case DbcAttributeValueType.Hex:
            case DbcAttributeValueType.Float:
                ParseRange(rest, definition, statement, context);
                break;
            case DbcAttributeValueType.Enum:
                foreach (Match enumMatch in QuotedValuePattern.Matches(rest))
                    definition.EnumValues.Add(DbcText.Unescape(enumMatch.Groups[1].Value));
                break;
        }

        var existing = context.Document.FindAttributeDefinition(definition.Name);
        if (existing != null)
        {
            context.Warning(statement, $"Attribute '{definition.Name}' is defined more than once. The last definition wins.");
            context.Document.AttributeDefinitions.Remove(existing);
        }

        context.Document.AttributeDefinitions.Add(definition);
    }

    private static void ParseRange(
        string text,
        DbcAttributeDefinition definition,
        DbcStatement statement,
        DbcParseContext context)
    {
        var parts = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            definition.Minimum = DbcParseHelpers.ParseDouble(parts[0], statement, context, "minimum");
            definition.Maximum = DbcParseHelpers.ParseDouble(parts[1], statement, context, "maximum");
        }
    }

    internal static DbcAttributeObjectType? ParseObjectType(string token)
    {
        if (string.IsNullOrEmpty(token))
            return DbcAttributeObjectType.Network;

        return token.ToUpperInvariant() switch
        {
            "BU_" => DbcAttributeObjectType.Node,
            "BO_" => DbcAttributeObjectType.Message,
            "SG_" => DbcAttributeObjectType.Signal,
            "EV_" => DbcAttributeObjectType.EnvironmentVariable,
            "BU_BO_REL_" => DbcAttributeObjectType.NodeToMessage,
            "BU_SG_REL_" => DbcAttributeObjectType.NodeToSignal,
            "BU_EV_REL_" => DbcAttributeObjectType.NodeToEnvironmentVariable,
            _ => null
        };
    }
}
