using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
