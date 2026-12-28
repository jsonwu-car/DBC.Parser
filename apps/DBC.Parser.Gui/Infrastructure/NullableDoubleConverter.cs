using System.Globalization;
using System.Windows.Data;

namespace DBC.Parser.Gui.Infrastructure;

public sealed class NullableDoubleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double number ? number.ToString(culture) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
            return null;

        if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out var number))
            return number;

        if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            return number;

        return Binding.DoNothing;
    }
}
