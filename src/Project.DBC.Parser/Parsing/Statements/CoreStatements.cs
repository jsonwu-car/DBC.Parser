using System.Text.RegularExpressions;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Parsing.Statements;

internal sealed class VersionStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^""(?<version>(?:[^""\\]|\\.)*)""\s*;?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "VERSION statement must contain a quoted version string.");
            return;
        }

        context.Document.Version = DbcText.Unescape(match.Groups["version"].Value);
    }
}

internal sealed class NamespaceStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var body = statement.Body.Trim().TrimStart(':');
        foreach (var token in body.Split(
                     new[] { ' ', '\t', '\r', '\n', ',', ';' },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            if (token == ":" || string.Equals(token, "NS_", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!context.Document.NewSymbols.Contains(token))
                context.Document.NewSymbols.Add(token);
        }
    }
}

internal sealed class BitTimingStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^:\s*(?:(?<baudrate>\d+)\s*:\s*(?<btr1>\d+)\s*,\s*(?<btr2>\d+))?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Warning(statement, "BS_ statement has an unexpected format.");
            return;
        }

        if (!match.Groups["baudrate"].Success)
            return;

        if (!int.TryParse(match.Groups["baudrate"].Value, out var baudrate))
        {
            context.Error(statement, "BS_ statement contains an invalid baudrate.");
            return;
        }

        int.TryParse(match.Groups["btr1"].Value, out var btr1);
        int.TryParse(match.Groups["btr2"].Value, out var btr2);
        context.Document.BitTiming = new DbcBitTiming(baudrate, btr1, btr2);
    }
}

internal sealed class NodeStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var body = statement.Body.Trim().TrimStart(':');
        foreach (var name in DbcParseHelpers.SplitNames(body))
        {
            if (context.Document.FindNode(name) == null)
                context.Document.Nodes.Add(new DbcNode(name));
        }
    }
}
