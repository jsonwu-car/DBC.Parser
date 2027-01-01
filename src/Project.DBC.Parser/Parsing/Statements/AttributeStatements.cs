using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Parsing.Statements;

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

internal sealed class AttributeDefaultStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^""(?<name>(?:[^""\\]|\\.)*)""\s+(?<value>.+?)\s*;?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "BA_DEF_DEF_ statement has an unexpected format.");
            return;
        }

        var name = DbcText.Unescape(match.Groups["name"].Value);
        var definition = context.Document.FindAttributeDefinition(name);
        if (definition == null)
        {
            context.Warning(statement, $"Default value for attribute '{name}' appears before its definition.");
            return;
        }

        var rawValue = match.Groups["value"].Value.Trim();
        if (rawValue.Length >= 2 && rawValue[0] == '"' && rawValue[rawValue.Length - 1] == '"')
            rawValue = DbcText.Unescape(rawValue.Substring(1, rawValue.Length - 2));

        definition.DefaultValue = rawValue;
    }
}

internal sealed class AttributeValueStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var tokens = DbcLexer.Tokenize(statement.Body).ToList();
        while (tokens.Count > 0 && tokens[tokens.Count - 1].Value == ";")
            tokens.RemoveAt(tokens.Count - 1);

        if (tokens.Count < 2)
        {
            context.Error(statement, "BA_ statement has an unexpected format.");
            return;
        }

        var name = tokens[0].Value;
        var target = tokens[1];
        var targetKeyword = target.IsQuoted ? string.Empty : target.Value.ToUpperInvariant();

        switch (targetKeyword)
        {
            case "BU_":
            {
                if (tokens.Count < 4)
                {
                    context.Error(statement, "BA_ BU_ statement has an unexpected format.");
                    return;
                }

                var node = context.Document.FindNode(tokens[2].Value);
                if (node == null)
                {
                    context.Warning(statement, $"BA_ references an unknown node '{tokens[2].Value}'.");
                    return;
                }

                node.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            case "BO_":
            {
                if (tokens.Count < 4
                    || !DbcParseHelpers.TryParseUInt(tokens[2].Value, out var id))
                {
                    context.Error(statement, "BA_ BO_ statement has an unexpected format.");
                    return;
                }

                var message = context.Document.FindMessage(id);
                if (message == null)
                {
                    context.Warning(statement, $"BA_ references an unknown message 0x{id:X}.");
                    return;
                }

                message.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            case "SG_":
            {
                if (tokens.Count < 5
                    || !DbcParseHelpers.TryParseUInt(tokens[2].Value, out var id))
                {
                    context.Error(statement, "BA_ SG_ statement has an unexpected format.");
                    return;
                }

                var signal = context.Document.FindMessage(id)?.FindSignal(tokens[3].Value);
                if (signal == null)
                {
                    context.Warning(statement, "BA_ SG_ references an unknown message or signal.");
                    return;
                }

                signal.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 4, out var quoted), quoted));
                return;
            }

            case "EV_":
            {
                if (tokens.Count < 4)
                {
                    context.Error(statement, "BA_ EV_ statement has an unexpected format.");
                    return;
                }

                var environment = context.Document.FindEnvironmentVariable(tokens[2].Value);
                if (environment == null)
                {
                    context.Warning(statement, "BA_ EV_ references an unknown environment variable.");
                    return;
                }

                environment.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            default:
                context.Document.Attributes.Add(
                    new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 1, out var networkQuoted), networkQuoted));
                return;
        }
    }
}
