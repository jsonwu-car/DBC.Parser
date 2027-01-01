using System.Text;

namespace Project.DBC.Parser.Services;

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
