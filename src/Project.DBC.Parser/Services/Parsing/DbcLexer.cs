using System.Text;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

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
