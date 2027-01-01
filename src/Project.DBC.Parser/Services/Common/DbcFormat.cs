using System.Globalization;

namespace Project.DBC.Parser.Services;

public static class DbcFormat
{
    public static string Number(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return "0";

        if (value == Math.Truncate(value) && Math.Abs(value) < 9.007199254740992E15)
            return ((long)value).ToString(CultureInfo.InvariantCulture);

        return value.ToString("G15", CultureInfo.InvariantCulture);
    }
}
