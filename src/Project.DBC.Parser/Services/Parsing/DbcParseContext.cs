using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

public sealed class DbcParseContext
{
    private readonly List<DbcDiagnostic> _diagnostics;

    public DbcParseContext(
        DbcDocument document,
        DbcParseOptions options,
        List<DbcDiagnostic> diagnostics)
    {
        Document = document;
        Options = options;
        _diagnostics = diagnostics;
    }

    public DbcDocument Document { get; }

    public DbcParseOptions Options { get; }

    public DbcMessage? CurrentMessage { get; set; }

    public void Info(DbcStatement statement, string message) =>
        Add(DbcDiagnosticLevel.Info, message, statement);

    public void Warning(DbcStatement statement, string message) =>
        Add(DbcDiagnosticLevel.Warning, message, statement);

    public void Error(DbcStatement statement, string message)
    {
        Add(DbcDiagnosticLevel.Error, message, statement);
        if (Options.ThrowOnError)
            throw new DbcParseException(message, statement.LineNumber, statement.Keyword);
    }

    public void Add(DbcDiagnosticLevel level, string message, DbcStatement statement) =>
        _diagnostics.Add(new DbcDiagnostic(level, message, statement.LineNumber, statement.Keyword, statement.Text));
}
