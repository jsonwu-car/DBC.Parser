namespace Project.DBC.Parser.Parsing;

public enum DbcDiagnosticLevel
{
    Info,
    Warning,
    Error
}

public sealed class DbcDiagnostic
{
    public DbcDiagnostic(
        DbcDiagnosticLevel level,
        string message,
        int? lineNumber = null,
        string? keyword = null,
        string? statement = null)
    {
        Level = level;
        Message = message;
        LineNumber = lineNumber;
        Keyword = keyword;
        Statement = statement;
    }

    public DbcDiagnosticLevel Level { get; }

    public string Message { get; }

    public int? LineNumber { get; }

    public string? Keyword { get; }

    public string? Statement { get; }

    public override string ToString()
    {
        var location = LineNumber.HasValue ? $"line {LineNumber}" : "unknown location";
        var keyword = string.IsNullOrEmpty(Keyword) ? string.Empty : $" [{Keyword}]";
        return $"{Level}: {location}{keyword}: {Message}";
    }
}

public sealed class DbcParseResult
{
    public DbcParseResult(Model.DbcDocument document, IReadOnlyList<DbcDiagnostic> diagnostics)
    {
        Document = document;
        Diagnostics = diagnostics;
    }

    public Model.DbcDocument Document { get; }

    public IReadOnlyList<DbcDiagnostic> Diagnostics { get; }

    public bool HasErrors => Diagnostics.Any(d => d.Level == DbcDiagnosticLevel.Error);

    public bool HasWarnings => Diagnostics.Any(d => d.Level == DbcDiagnosticLevel.Warning);
}

public sealed class DbcParseException : Exception
{
    public DbcParseException(string message, int? lineNumber = null, string? keyword = null)
        : base(message)
    {
        LineNumber = lineNumber;
        Keyword = keyword;
    }

    public int? LineNumber { get; }

    public string? Keyword { get; }
}
