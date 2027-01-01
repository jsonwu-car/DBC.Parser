using System.Text;

namespace Project.DBC.Parser.Services;

public sealed class DbcParseOptions
{
    public static DbcParseOptions Default { get; } = new();

    public bool IgnoreUnknownStatements { get; set; } = true;

    public bool PreserveUnknownStatements { get; set; } = true;

    public bool ThrowOnError { get; set; }

    public Encoding Encoding { get; set; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);
}
