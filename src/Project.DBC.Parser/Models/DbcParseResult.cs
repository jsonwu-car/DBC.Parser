using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcParseResult
{
    public DbcParseResult(DbcDocument document, IReadOnlyList<DbcDiagnostic> diagnostics)
    {
        Document = document;
        Diagnostics = diagnostics;
    }

    public DbcDocument Document { get; }

    public IReadOnlyList<DbcDiagnostic> Diagnostics { get; }

    public bool HasErrors => Diagnostics.Any(d => d.Level == DbcDiagnosticLevel.Error);

    public bool HasWarnings => Diagnostics.Any(d => d.Level == DbcDiagnosticLevel.Warning);
}
