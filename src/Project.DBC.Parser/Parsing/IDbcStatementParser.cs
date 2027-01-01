namespace Project.DBC.Parser.Parsing;

public interface IDbcStatementParser
{
    void Parse(DbcStatement statement, DbcParseContext context);
}

public sealed class DbcStatementParserRegistry
{
    private readonly Dictionary<string, IDbcStatementParser> _parsers =
        new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<string> Keywords => _parsers.Keys;

    public void Register(string keyword, IDbcStatementParser parser)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            throw new ArgumentException("Keyword must not be empty.", nameof(keyword));
        ArgumentNullException.ThrowIfNull(parser);
        _parsers[keyword] = parser;
    }

    public void Register(IDbcStatementParser parser, params string[] keywords)
    {
        ArgumentNullException.ThrowIfNull(parser);
        foreach (var keyword in keywords)
            Register(keyword, parser);
    }

    public bool TryGet(string keyword, out IDbcStatementParser? parser) =>
        _parsers.TryGetValue(keyword, out parser);

    public static DbcStatementParserRegistry CreateDefault() =>
        DbcStatementParserFactory.CreateDefault();
}
