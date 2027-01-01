using Project.DBC.Parser.Building;
using Project.DBC.Parser.Model;
using Project.DBC.Parser.Parsing;
using Project.DBC.Parser.Writing;

namespace Project.DBC.Parser;

public static class DbcFile
{
    public static DbcParseResult Load(string path, DbcParseOptions? options = null) =>
        new DbcFileParser().ParseFile(path, options);

    public static Task<DbcParseResult> LoadAsync(
        string path,
        DbcParseOptions? options = null,
        CancellationToken cancellationToken = default) =>
        new DbcFileParser().ParseFileAsync(path, options, cancellationToken);

    public static DbcParseResult Parse(string? content, DbcParseOptions? options = null) =>
        new DbcFileParser().Parse(content, options);

    public static DbcParseResult Parse(Stream stream, DbcParseOptions? options = null) =>
        new DbcFileParser().Parse(stream, options);

    public static void Save(DbcDocument document, string path, DbcWriterOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path must not be empty.", nameof(path));

        var content = new DbcFileWriter(options).Write(document);
        File.WriteAllText(path, content, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static async Task SaveAsync(
        DbcDocument document,
        string path,
        DbcWriterOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path must not be empty.", nameof(path));

        var content = new DbcFileWriter(options).Write(document);
        await File.WriteAllTextAsync(
                path,
                content,
                new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken)
            .ConfigureAwait(false);
    }

    public static string Generate(DbcDocument document, DbcWriterOptions? options = null) =>
        new DbcFileWriter(options).Write(document);

    public static DbcDocumentBuilder CreateBuilder(string version = "1.0") =>
        new(version);
}
