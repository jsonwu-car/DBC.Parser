using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
