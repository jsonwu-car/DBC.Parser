using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Project.DBC.Parser.Gui.Controls;

public sealed class IconView : System.Windows.Controls.Control
{
    private static readonly ConcurrentDictionary<string, Geometry?> Cache = new();
    private static readonly Brush DefaultForeground = CreateBrush("#64748B");

    public static readonly DependencyProperty IconKeyProperty = DependencyProperty.Register(
        nameof(IconKey),
        typeof(string),
        typeof(IconView),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender, OnIconChanged));

    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness),
        typeof(double),
        typeof(IconView),
        new FrameworkPropertyMetadata(1.7, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsFilledProperty = DependencyProperty.Register(
        nameof(IsFilled),
        typeof(bool),
        typeof(IconView),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public IconView()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Width = 14;
        Height = 14;
    }

    public string IconKey
    {
        get => (string)GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public bool IsFilled
    {
        get => (bool)GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((IconView)d).InvalidateVisual();

    private static Brush CreateBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static Geometry? ResolveGeometry(string key)
    {
        if (string.IsNullOrEmpty(key))
            return null;
        return Cache.GetOrAdd(key, k =>
        {
            var normalized = char.ToUpperInvariant(k[0]) + k.Substring(1);
            var resource = Application.Current?.TryFindResource("Icon." + normalized) as Geometry;
            if (resource is not null && resource.CanFreeze && !resource.IsFrozen)
                resource.Freeze();
            return resource;
        });
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var geometry = ResolveGeometry(IconKey);
        if (geometry is null || RenderSize.Width <= 0 || RenderSize.Height <= 0)
            return;

        var brush = Foreground ?? DefaultForeground;
        var size = Math.Min(RenderSize.Width, RenderSize.Height);
        var scale = size / 24.0;
        var offsetX = (RenderSize.Width - 24.0 * scale) / 2.0;
        var offsetY = (RenderSize.Height - 24.0 * scale) / 2.0;
        var filled = IsFilled || string.Equals(IconKey, "brand", StringComparison.OrdinalIgnoreCase);

        dc.PushTransform(new TranslateTransform(offsetX, offsetY));
        dc.PushTransform(new ScaleTransform(scale, scale));
        if (filled)
        {
            dc.DrawGeometry(brush, null, geometry);
        }
        else
        {
            var pen = new Pen(brush, Math.Max(0.1, StrokeThickness / scale))
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            dc.DrawGeometry(null, pen, geometry);
        }

        dc.Pop();
        dc.Pop();
    }
}
