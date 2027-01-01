namespace Project.DBC.Parser.Parsing.Statements;

internal sealed class UnsupportedStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        context.Warning(
            statement,
            $"Statement '{statement.Keyword}' is not interpreted by this parser and is preserved verbatim.");

        if (context.Options.PreserveUnknownStatements)
            context.Document.UnknownStatements.Add(statement.Text);
    }
}
