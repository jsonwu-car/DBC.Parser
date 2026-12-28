using System.Windows.Media;

namespace DBC.Parser.Gui.Infrastructure;

public static class SignalPalette
{
    private static readonly string[] Colors =
    {
        "#2563EB",
        "#0EA5A4",
        "#F59E0B",
        "#8B5CF6",
        "#EC4899",
        "#10B981",
        "#EF4444",
        "#6366F1",
        "#14B8A6",
        "#F97316",
        "#06B6D4",
        "#A855F7",
        "#22C55E",
        "#E11D48",
        "#64748B",
        "#3B82F6"
    };

    private static readonly SolidColorBrush[] Brushes = Colors
        .Select(color =>
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            return brush;
        })
        .ToArray();

    public static SolidColorBrush BrushAt(int index)
    {
        if (index < 0)
            index = 0;

        return Brushes[index % Brushes.Length];
    }
}
