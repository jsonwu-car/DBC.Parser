using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
