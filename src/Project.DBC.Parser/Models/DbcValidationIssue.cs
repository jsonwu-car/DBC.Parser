using Project.DBC.Parser.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcValidationIssue
{
    public DbcValidationIssue(DbcIssueLevel level, string message, object? source = null)
    {
        Level = level;
        Message = message;
        Source = source;
    }

    public DbcIssueLevel Level { get; }

    public string Message { get; }

    public object? Source { get; }

    public override string ToString()
    {
        var source = Source?.ToString();
        return string.IsNullOrEmpty(source)
            ? $"{Level}: {Message}"
            : $"{Level}: {source}: {Message}";
    }
}
