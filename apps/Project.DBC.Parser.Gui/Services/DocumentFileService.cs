using System.IO;
using System.Text;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;
using Project.DBC.Parser.Parsing;
using Project.DBC.Parser.Writing;

namespace Project.DBC.Parser.Gui.Services;

public sealed class DocumentFileService
{
    public const int MaxImportBytes = 12 * 1024 * 1024;

    public DbcParseResult LoadDocument(string path)
    {
        var result = DbcFile.Load(path);
        DemoDocumentFactory.EnsureStandardDefinitions(result.Document);
        return result;
    }

    public DbcDocument CreateEmptyDocument()
    {
        var doc = new DbcDocument
        {
            Version = "1.0",
            BitTiming = new DbcBitTiming(500000, 1, 2)
        };
        DemoDocumentFactory.AddDefaultDefinitions(doc);
        doc.Attributes.Add("BusType", "CAN", isQuoted: true);
        return doc;
    }

    public DbcDocument CreateDemoDocument() => DemoDocumentFactory.CreateDemo();

    public DbcParseResult? TryLoadEmbeddedDesktop()
    {
        var embedded = DatabaseFileLoader.TryLoadEmbeddedDesktop();
        if (embedded is not null)
            DemoDocumentFactory.EnsureStandardDefinitions(embedded.Document);
        return embedded;
    }

    public SavedDocumentText SaveDocument(DbcDocument document, string path)
    {
        var text = new DbcFileWriter(new DbcWriterOptions()).Write(document);
        File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        var normalized = text.Replace("\r\n", "\n");
        var lineCount = normalized.TrimEnd('\n').Split('\n').Length;
        return new SavedDocumentText(text, lineCount);
    }

    public static string EnsureDbcFileName(string name)
    {
        var baseName = string.IsNullOrWhiteSpace(name) ? "database.dbc" : name;
        foreach (var ch in Path.GetInvalidFileNameChars())
            baseName = baseName.Replace(ch, '_');
        return baseName.EndsWith(".dbc", StringComparison.OrdinalIgnoreCase) ? baseName : baseName + ".dbc";
    }
}

public sealed record SavedDocumentText(string Text, int LineCount);
