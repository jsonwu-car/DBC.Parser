using System.Text;

namespace Project.DBC.Parser.Parsing;

public readonly struct DbcToken
{
    public DbcToken(string value, bool isQuoted)
    {
        Value = value;
        IsQuoted = isQuoted;
    }

    public string Value { get; }

    public bool IsQuoted { get; }

    public override string ToString() => IsQuoted ? $"\"{Value}\"" : Value;
}

public static class DbcLexer
{
    public static IReadOnlyList<DbcToken> Tokenize(string? text)
    {
        var tokens = new List<DbcToken>();
        if (string.IsNullOrEmpty(text))
            return tokens;

        var index = 0;
        while (index < text.Length)
        {
            var current = text[index];
            if (char.IsWhiteSpace(current))
            {
                index++;
                continue;
            }

            if (current == ';')
            {
                tokens.Add(new DbcToken(";", false));
                index++;
                continue;
            }

            if (current == '"')
            {
                var value = new StringBuilder();
                index++;
                while (index < text.Length)
                {
                    var character = text[index];
                    if (character == '\\' && index + 1 < text.Length)
                    {
                        DbcText.AppendUnescaped(value, text[index + 1]);
                        index += 2;
                        continue;
                    }

                    if (character == '"')
                    {
                        index++;
                        break;
                    }

                    value.Append(character);
                    index++;
                }

                tokens.Add(new DbcToken(value.ToString(), true));
                continue;
            }

            var start = index;
            while (index < text.Length)
            {
                var character = text[index];
                if (char.IsWhiteSpace(character) || character == ';' || character == '"')
                    break;
                index++;
            }

            tokens.Add(new DbcToken(text.Substring(start, index - start), false));
        }

        return tokens;
    }
}

public static class DbcText
{
    public static string Unescape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == '\\' && index + 1 < value.Length)
            {
                AppendUnescaped(builder, value[index + 1]);
                index++;
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    internal static void AppendUnescaped(StringBuilder builder, char escaped)
    {
        switch (escaped)
        {
            case 'n':
                builder.Append('\n');
                break;
            case 'r':
                builder.Append('\r');
                break;
            case 't':
                builder.Append('\t');
                break;
            case '"':
                builder.Append('"');
                break;
            case '\\':
                builder.Append('\\');
                break;
            default:
                builder.Append(escaped);
                break;
        }
    }

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\r':
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }
}
