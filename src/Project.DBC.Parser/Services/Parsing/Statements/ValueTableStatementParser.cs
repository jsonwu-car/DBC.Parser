using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class ValueTableStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var tokens = DbcLexer.Tokenize(statement.Body).ToList();
        while (tokens.Count > 0 && tokens[tokens.Count - 1].Value == ";")
            tokens.RemoveAt(tokens.Count - 1);

        if (tokens.Count < 1)
        {
            context.Error(statement, "VAL_TABLE_ statement has an unexpected format.");
            return;
        }

        var table = new DbcValueTable(tokens[0].Value);
        for (var index = 1; index + 1 < tokens.Count; index += 2)
        {
            if (!DbcParseHelpers.TryParseLong(tokens[index].Value, out var value))
            {
                context.Warning(statement, $"VAL_TABLE_ contains an invalid numeric value '{tokens[index].Value}'.");
                break;
            }

            table.Values[value] = tokens[index + 1].Value;
        }

        var existing = context.Document.FindValueTable(table.Name);
        if (existing != null)
            context.Document.ValueTables.Remove(existing);

        context.Document.ValueTables.Add(table);
    }
}
