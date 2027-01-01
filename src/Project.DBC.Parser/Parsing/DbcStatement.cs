namespace Project.DBC.Parser.Parsing;

public sealed class DbcStatement
{
    public DbcStatement(string keyword, string text, int lineNumber)
    {
        Keyword = keyword ?? string.Empty;
        Text = text ?? string.Empty;
        LineNumber = lineNumber;
        var body = Text.Length > Keyword.Length ? Text.Substring(Keyword.Length) : string.Empty;
        Body = body.Trim();
    }

    public string Keyword { get; }

    public string Text { get; }

    public string Body { get; }

    public int LineNumber { get; }

    public override string ToString() => $"{Keyword} (line {LineNumber})";
}
