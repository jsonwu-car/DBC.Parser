namespace Project.DBC.Parser.Models;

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
