using System.Text;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

internal sealed class DbcStatementReader
{
    private static readonly HashSet<string> TerminatedKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "CM_",
        "BA_DEF_",
        "BA_DEF_REL_",
        "BA_DEF_DEF_",
        "BA_DEF_DEF_REL_",
        "BA_",
        "BA_REL_",
        "VAL_",
        "VAL_TABLE_",
        "SIG_GROUP_",
        "SIG_VALTYPE_",
        "EV_",
        "EV_DATA_",
        "ENVVAR_DATA_",
        "BO_TX_BU_",
        "SG_MUL_VAL_",
        "SIG_TYPE_REF_",
        "SGTYPE_",
        "SGTYPE_VAL_",
        "BA_DEF_SGTYPE_",
        "BA_SGTYPE_",
        "SIGTYPE_VALTYPE_",
        "CAT_DEF_",
        "CAT_",
        "FILTER"
    };

    private static readonly HashSet<string> NamespaceBoundaryKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "BS_",
        "BU_",
        "BO_",
        "EV_"
    };

    private readonly TextReader _reader;
    private string? _pendingLine;
    private int _pendingLineNumber;
    private int _lineNumber;

    public DbcStatementReader(TextReader reader)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    }

    public IEnumerable<DbcStatement> Read(ICollection<DbcDiagnostic> diagnostics)
    {
        while (true)
        {
            string? line;
            int lineNumber;
            if (_pendingLine != null)
            {
                line = _pendingLine;
                lineNumber = _pendingLineNumber;
                _pendingLine = null;
            }
            else
            {
                line = _reader.ReadLine();
                lineNumber = ++_lineNumber;
            }

            if (line == null)
                yield break;

            if (lineNumber == 1 && line.Length > 0 && line[0] == '\uFEFF')
                line = line.Substring(1);

            var trimmed = line.Trim();
            if (trimmed.Length == 0)
                continue;

            var keyword = GetKeyword(trimmed);
            if (keyword.Length == 0)
                continue;

            if (string.Equals(keyword, "NS_", StringComparison.OrdinalIgnoreCase))
            {
                var startLine = lineNumber;
                var builder = new StringBuilder(trimmed);
                while (true)
                {
                    var next = _reader.ReadLine();
                    if (next == null)
                        break;
                    _lineNumber++;

                    var nextTrimmed = next.Trim();
                    if (nextTrimmed.Length == 0)
                        continue;

                    if (NamespaceBoundaryKeywords.Contains(GetKeyword(nextTrimmed)))
                    {
                        _pendingLine = next;
                        _pendingLineNumber = _lineNumber;
                        break;
                    }

                    builder.Append('\n').Append(nextTrimmed);
                }

                yield return new DbcStatement(keyword, builder.ToString(), startLine);
                continue;
            }

            if (TerminatedKeywords.Contains(keyword))
            {
                var startLine = lineNumber;
                var builder = new StringBuilder(trimmed);
                while (!HasTerminator(builder.ToString()))
                {
                    var next = _reader.ReadLine();
                    if (next == null)
                    {
                        diagnostics.Add(new DbcDiagnostic(
                            DbcDiagnosticLevel.Warning,
                            "Statement is not terminated by ';'. The end of the file was reached.",
                            startLine,
                            keyword,
                            builder.ToString()));
                        break;
                    }

                    _lineNumber++;
                    builder.Append('\n').Append(next.Trim());
                }

                yield return new DbcStatement(keyword, builder.ToString(), startLine);
                continue;
            }

            yield return new DbcStatement(keyword, trimmed, lineNumber);
        }
    }

    private static string GetKeyword(string line)
    {
        var index = 0;
        while (index < line.Length)
        {
            var character = line[index];
            if (char.IsWhiteSpace(character) || character == ':')
                break;
            index++;
        }

        return line.Substring(0, index).Trim();
    }

    private static bool HasTerminator(string text)
    {
        var inQuotes = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (inQuotes && character == '\\')
            {
                index++;
                continue;
            }

            if (character == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (character != ';' || inQuotes)
                continue;

            var next = index + 1;
            while (next < text.Length && char.IsWhiteSpace(text[next]))
                next++;
            if (next == text.Length)
                return true;
        }

        return false;
    }
}
