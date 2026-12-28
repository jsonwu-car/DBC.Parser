using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DBC.Parser.Model;
using DBC.Parser.Parsing;

namespace DBC.Parser.Gui.Infrastructure;

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Collapsed;
}

public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasText = value is string text && !string.IsNullOrWhiteSpace(text);
        var invert = string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
        return hasText ^ invert ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
        return (value is null) ^ invert ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class EnumDisplayNameConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value switch
        {
            DbcByteOrder.BigEndian => "Motorola（大端）",
            DbcByteOrder.LittleEndian => "Intel（小端）",
            DbcValueType.Integer => "整数",
            DbcValueType.Float => "浮点 float32",
            DbcValueType.Double => "双精度 float64",
            DbcMultiplexKind.None => "无复用",
            DbcMultiplexKind.Multiplexor => "复用器 (M)",
            DbcMultiplexKind.Multiplexed => "被复用 (mN)",
            DbcAttributeObjectType.Network => "网络",
            DbcAttributeObjectType.Node => "节点",
            DbcAttributeObjectType.Message => "报文",
            DbcAttributeObjectType.Signal => "信号",
            DbcAttributeObjectType.EnvironmentVariable => "环境变量",
            DbcAttributeObjectType.NodeToMessage => "节点→报文",
            DbcAttributeObjectType.NodeToSignal => "节点→信号",
            DbcAttributeObjectType.NodeToEnvironmentVariable => "节点→环境变量",
            DbcAttributeValueType.Integer => "整数",
            DbcAttributeValueType.Hex => "十六进制",
            DbcAttributeValueType.Float => "浮点数",
            DbcAttributeValueType.String => "字符串",
            DbcAttributeValueType.Enum => "枚举",
            DbcAccessType.Unrestricted => "无限制",
            DbcAccessType.Write => "只写",
            DbcAccessType.ReadWrite => "读写",
            DbcAccessType.Read => "只读",
            DbcEnvironmentVariableType.Integer => "整数",
            DbcEnvironmentVariableType.Float => "浮点数",
            DbcDiagnosticLevel.Info => "信息",
            DbcDiagnosticLevel.Warning => "警告",
            DbcDiagnosticLevel.Error => "错误",
            _ => value?.ToString() ?? string.Empty
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class LogLineBrushConverter : IValueConverter
{
    private static readonly System.Windows.Media.Brush DefaultBrush = CreateBrush("#9CB0C7");
    private static readonly System.Windows.Media.Brush SuccessBrush = CreateBrush("#6EE7B7");
    private static readonly System.Windows.Media.Brush WarningBrush = CreateBrush("#FBBF24");
    private static readonly System.Windows.Media.Brush ErrorBrush = CreateBrush("#F87171");
    private static readonly System.Windows.Media.Brush AccentBrush = CreateBrush("#93C5FD");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value as string ?? string.Empty;
        if (text.Contains("错误", StringComparison.Ordinal) || text.Contains("失败", StringComparison.Ordinal))
            return ErrorBrush;
        if (text.Contains("警告", StringComparison.Ordinal))
            return WarningBrush;
        if (text.Contains("已保存", StringComparison.Ordinal) || text.Contains("解析完成", StringComparison.Ordinal))
            return SuccessBrush;
        if (text.Contains("已打开", StringComparison.Ordinal) || text.Contains("新建", StringComparison.Ordinal))
            return AccentBrush;
        return DefaultBrush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static System.Windows.Media.Brush CreateBrush(string color)
    {
        var brush = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}

public sealed class BooleanToYesNoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "是" : "否";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
