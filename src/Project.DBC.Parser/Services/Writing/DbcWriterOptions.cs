namespace Project.DBC.Parser.Services;

public sealed class DbcWriterOptions
{
    public static DbcWriterOptions Default { get; } = new();

    public string NewLine { get; set; } = "\r\n";

    public string Indent { get; set; } = "    ";

    public bool WriteNamespaceBlock { get; set; } = true;

    public bool WriteTrailingNewLine { get; set; } = true;
}
