using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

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
