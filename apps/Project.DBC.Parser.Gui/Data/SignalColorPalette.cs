using System.Windows.Media;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Data;

public static class SignalColorPalette
{
    private static readonly string[] HexColors =
    {
        "#2563EB", "#0EA5A4", "#F59E0B", "#8B5CF6", "#EC4899", "#10B981", "#EF4444", "#6366F1",
        "#14B8A6", "#F97316", "#06B6D4", "#A855F7", "#22C55E", "#E11D48", "#64748B", "#3B82F6"
    };

    private static readonly Color[] Colors = HexColors
        .Select(hex => (Color)ColorConverter.ConvertFromString(hex))
        .ToArray();

    private static readonly SolidColorBrush[] Brushes = Colors
        .Select(color => { var brush = new SolidColorBrush(color); brush.Freeze(); return brush; })
        .ToArray();

    public static Color ColorAt(int index)
    {
        if (index < 0)
            index = 0;
        return Colors[index % Colors.Length];
    }

    public static SolidColorBrush BrushAt(int index)
    {
        if (index < 0)
            index = 0;
        return Brushes[index % Brushes.Length];
    }

    public static int IndexOf(DbcDocument? doc, DbcSignal signal)
    {
        if (doc is null)
            return 0;
        var index = 0;
        foreach (var message in doc.Messages)
        {
            foreach (var item in message.Signals)
            {
                if (ReferenceEquals(item, signal))
                    return index;
                index++;
            }
        }

        return Math.Abs(signal.GetHashCode()) % Colors.Length;
    }

    public static Color ColorOf(DbcDocument? doc, DbcSignal signal) => ColorAt(IndexOf(doc, signal));

    public static SolidColorBrush BrushOf(DbcDocument? doc, DbcSignal signal) => BrushAt(IndexOf(doc, signal));

    public static Color BlendWithWhite(Color color, double whiteness)
    {
        var w = Math.Clamp(whiteness, 0, 1);
        return Color.FromRgb(
            (byte)Math.Round(color.R + (255 - color.R) * w),
            (byte)Math.Round(color.G + (255 - color.G) * w),
            (byte)Math.Round(color.B + (255 - color.B) * w));
    }

    public static SolidColorBrush BlendBrush(Color color, double whiteness)
    {
        var brush = new SolidColorBrush(BlendWithWhite(color, whiteness));
        brush.Freeze();
        return brush;
    }

    public static Color Shade(Color color, double factor)
    {
        var f = Math.Max(0, factor);
        return Color.FromRgb(
            (byte)Math.Clamp(Math.Round(color.R * f), 0, 255),
            (byte)Math.Clamp(Math.Round(color.G * f), 0, 255),
            (byte)Math.Clamp(Math.Round(color.B * f), 0, 255));
    }
}
