using System.Globalization;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

internal static class DbcParseHelpers
{
    public static bool TryParseDouble(string? text, out double value) =>
        double.TryParse(
            text?.Trim(),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);

    public static double ParseDouble(string? text, DbcStatement statement, DbcParseContext context, string field)
    {
        if (TryParseDouble(text, out var value))
            return value;
        context.Error(statement, $"Invalid numeric value for {field}: '{text}'.");
        return 0;
    }

    public static bool TryParseLong(string? text, out long value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return long.TryParse(trimmed.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);

        return long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParseUInt(string? text, out uint value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return uint.TryParse(trimmed.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);

        return uint.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParseInt(string? text, out int value) =>
        int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    public static List<string> SplitNames(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<string>();

        return text
            .Split(new[] { ' ', '\t', '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }

    public static string JoinTokens(IReadOnlyList<DbcToken> tokens, int startIndex, out bool isQuoted)
    {
        isQuoted = false;
        if (tokens.Count <= startIndex)
            return string.Empty;

        if (tokens.Count == startIndex + 1)
        {
            isQuoted = tokens[startIndex].IsQuoted;
            return tokens[startIndex].Value;
        }

        var values = new List<string>();
        for (var index = startIndex; index < tokens.Count; index++)
        {
            if (tokens[index].Value == ";")
                break;
            values.Add(tokens[index].Value);
        }

        return string.Join(" ", values);
    }
}
