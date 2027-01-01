using System.Globalization;

namespace Project.DBC.Parser.Gui.Data.Validation;

public static class DbcInputValidator
{
    public static string FormatId(uint id)
    {
        var value = id & 0x7FFFFFFFu;
        return "0x" + value.ToString("X", CultureInfo.InvariantCulture).PadLeft(3, '0');
    }

    public static bool IsExtendedId(uint id) => (id & 0x80000000u) != 0 || id > 0x7FFu;

    public static string FormatNumber(double? value)
    {
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            return "—";
        var number = value.Value;
        if (number == 0)
            return "0";
        if (number == Math.Truncate(number) && Math.Abs(number) < 9.007199254740992E15)
            return ((long)number).ToString(CultureInfo.InvariantCulture);
        return number.ToString("G12", CultureInfo.InvariantCulture);
    }

    public static string FormatNumber(double value) => FormatNumber((double?)value);

    public static string FormatNumberFixed(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return "0";
        if (value == 0)
            return "0";
        if (value == Math.Truncate(value) && Math.Abs(value) < 9.007199254740992E15)
            return ((long)value).ToString(CultureInfo.InvariantCulture);
        return value.ToString("G15", CultureInfo.InvariantCulture);
    }

    public static bool TryParseDouble(string? raw, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw))
            return false;
        return double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && !double.IsNaN(value) && !double.IsInfinity(value);
    }

    public static bool TryParseId(string? raw, out uint id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(raw))
            return false;
        var text = raw.Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            if (text.Length <= 2)
                return false;
            return uint.TryParse(text.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out id);
        }

        if (ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            id = (uint)(value & 0xFFFFFFFFUL);
            return true;
        }

        return false;
    }

    public static int ClampInt(int value, int min, int max, int fallback = 0)
    {
        if (min > max)
            return fallback;
        return Math.Min(max, Math.Max(min, value));
    }

    public static int ClampInt(string? raw, int min, int max, int fallback)
    {
        if (!TryParseDouble(raw, out var number))
            return fallback;
        return ClampInt((int)Math.Truncate(number), min, max, fallback);
    }

    public static string SanitizeIdentifier(string? raw)
    {
        var value = (raw ?? string.Empty).Trim();
        var chars = new List<char>(value.Length);
        var lastUnderscore = false;
        foreach (var ch in value)
        {
            char next;
            if (char.IsWhiteSpace(ch))
                next = '_';
            else if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_')
                next = ch;
            else
                next = '_';

            if (next == '_')
            {
                if (lastUnderscore)
                    continue;
                lastUnderscore = true;
            }
            else
            {
                lastUnderscore = false;
            }

            chars.Add(next);
        }

        var result = new string(chars.ToArray());
        if (result.Length == 0)
            return string.Empty;
        if (char.IsDigit(result[0]))
            result = "_" + result;
        return result;
    }

    public static string UniqueName(IEnumerable<string> existing, string baseName)
    {
        var set = new HashSet<string>(existing, StringComparer.Ordinal);
        if (!set.Contains(baseName))
            return baseName;
        var index = 2;
        while (set.Contains($"{baseName}_{index}"))
            index++;
        return $"{baseName}_{index}";
    }

    public static bool IsHexByte(string? text, out byte value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var clean = text.Trim();
        if (clean.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            clean = clean.Substring(2);
        if (clean.Length is < 1 or > 2)
            return false;
        foreach (var ch in clean)
        {
            if (!Uri.IsHexDigit(ch))
                return false;
        }

        value = byte.Parse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return true;
    }
}
