using System.Windows.Media;
using Project.DBC.Parser.Gui.Data.Enums;

namespace Project.DBC.Parser.Gui.Data;

public static class UiBrushes
{
    private static SolidColorBrush Create(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public static readonly SolidColorBrush Ink = Create("#0F172A");
    public static readonly SolidColorBrush Text = Create("#334155");
    public static readonly SolidColorBrush Muted = Create("#64748B");
    public static readonly SolidColorBrush Subtle = Create("#94A3B8");
    public static readonly SolidColorBrush Accent = Create("#2F6FED");
    public static readonly SolidColorBrush AccentBlue = Create("#1D4ED8");
    public static readonly SolidColorBrush AccentSoft = Create("#EAF2FF");
    public static readonly SolidColorBrush Green = Create("#15803D");
    public static readonly SolidColorBrush GreenDark = Create("#166534");
    public static readonly SolidColorBrush GreenBg = Create("#F0FDF4");
    public static readonly SolidColorBrush GreenBorder = Create("#C5EBD2");
    public static readonly SolidColorBrush Teal = Create("#0F766E");
    public static readonly SolidColorBrush TealBg = Create("#E8FAF6");
    public static readonly SolidColorBrush Amber = Create("#B45309");
    public static readonly SolidColorBrush AmberDark = Create("#9A5B00");
    public static readonly SolidColorBrush AmberBg = Create("#FFF8EA");
    public static readonly SolidColorBrush AmberBorder = Create("#F1DBB1");
    public static readonly SolidColorBrush Red = Create("#B91C1C");
    public static readonly SolidColorBrush RedDanger = Create("#DC2626");
    public static readonly SolidColorBrush RedBg = Create("#FEF2F2");
    public static readonly SolidColorBrush RedBorder = Create("#FBCACA");
    public static readonly SolidColorBrush BlueBg = Create("#EDF4FF");
    public static readonly SolidColorBrush BlueBorder = Create("#D3E2FF");
    public static readonly SolidColorBrush Purple = Create("#7C3AED");
    public static readonly SolidColorBrush Blue = Create("#2563EB");
    public static readonly SolidColorBrush GrayChipBg = Create("#F1F5F9");
    public static readonly SolidColorBrush GrayChipBorder = Create("#E3E9F2");
    public static readonly SolidColorBrush White = Create("#FFFFFF");
    public static readonly SolidColorBrush Transparent = Create("#00000000");
    public static readonly SolidColorBrush IconGray = Create("#64748B");
    public static readonly SolidColorBrush IconBlue = Create("#2F6FED");

    public static SolidColorBrush CategoryTint(string tint) => tint switch
    {
        "amber" => Create("#D97706"),
        "green" => Create("#0D9488"),
        "purple" => Create("#7C3AED"),
        "red" => Create("#DC2626"),
        "blue" => Create("#2F6FED"),
        _ => Create("#64748B")
    };

    public static SolidColorBrush SeverityForeground(SeverityKind severity) => severity switch
    {
        SeverityKind.Error => Red,
        SeverityKind.Warning => Amber,
        _ => AccentBlue
    };

    public static SolidColorBrush SeverityBackground(SeverityKind severity) => severity switch
    {
        SeverityKind.Error => RedBg,
        SeverityKind.Warning => AmberBg,
        _ => BlueBg
    };

    public static SolidColorBrush SeverityBorder(SeverityKind severity) => severity switch
    {
        SeverityKind.Error => RedBorder,
        SeverityKind.Warning => AmberBorder,
        _ => BlueBorder
    };
}
