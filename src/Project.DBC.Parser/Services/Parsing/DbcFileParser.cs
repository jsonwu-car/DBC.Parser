using System.Text;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

public sealed class DbcFileParser
{
    private readonly DbcStatementParserRegistry _registry;

    public DbcFileParser()
        : this(DbcStatementParserRegistry.CreateDefault())
    {
    }

    public DbcFileParser(DbcStatementParserRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public DbcParseResult Parse(string? content, DbcParseOptions? options = null)
    {
        options ??= new DbcParseOptions();
        var document = new DbcDocument();
        var diagnostics = new List<DbcDiagnostic>();
        var context = new DbcParseContext(document, options, diagnostics);

        using var reader = new StringReader(content ?? string.Empty);
        var statementReader = new DbcStatementReader(reader);
        foreach (var statement in statementReader.Read(diagnostics))
        {
            if (_registry.TryGet(statement.Keyword, out var parser) && parser != null)
            {
                parser.Parse(statement, context);
                continue;
            }

            if (!options.IgnoreUnknownStatements)
            {
                context.Error(statement, $"Unknown DBC statement '{statement.Keyword}'.");
                continue;
            }

            if (options.PreserveUnknownStatements)
                document.UnknownStatements.Add(statement.Text);
            context.Info(statement, $"Ignored unknown DBC statement '{statement.Keyword}'.");
        }

        return new DbcParseResult(document, diagnostics);
    }

    public DbcParseResult Parse(Stream stream, DbcParseOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        options ??= new DbcParseOptions();
        using var reader = new StreamReader(
            stream,
            options.Encoding,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: true);
        return Parse(reader.ReadToEnd(), options);
    }

    public DbcParseResult ParseFile(string path, DbcParseOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path must not be empty.", nameof(path));

        options ??= new DbcParseOptions();
        var content = File.ReadAllText(path, options.Encoding);
        return Parse(content, options);
    }

    public async Task<DbcParseResult> ParseFileAsync(
        string path,
        DbcParseOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path must not be empty.", nameof(path));

        options ??= new DbcParseOptions();
        var content = await File.ReadAllTextAsync(path, options.Encoding, cancellationToken)
            .ConfigureAwait(false);
        return Parse(content, options);
    }
}
