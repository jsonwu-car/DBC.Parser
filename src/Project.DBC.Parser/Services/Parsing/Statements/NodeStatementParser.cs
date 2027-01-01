using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
