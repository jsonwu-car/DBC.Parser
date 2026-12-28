using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.ViewModels;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.Controls;

/// <summary>
/// Vector DBC Viewer 风格的信号位布局可视化控件。
/// 以字节 / 位网格的方式展示报文负载中各信号的占位情况。
/// </summary>
public sealed class SignalLayoutControl : FrameworkElement
{
    private const double LabelWidth = 56;
    private const double CellWidth = 34;
    private const double RowHeight = 26;
    private const double HeaderHeight = 28;
    private const double SlotPadding = 3;

    private static readonly Brush EmptyCellBrush = CreateFrozenBrush("#F8FAFC");
    private static readonly Pen EmptyCellPen = CreateFrozenPen("#E2E8F0", 1);
    private static readonly Brush GridTextBrush = CreateFrozenBrush("#7C8BA1");
    private static readonly Brush HeaderTextBrush = CreateFrozenBrush("#475569");
    private static readonly Brush LabelTextBrush = CreateFrozenBrush("#334155");
    private static readonly Brush HeaderBandBrush = CreateFrozenBrush("#F1F5FB");
    private static readonly Brush RowBandBrush = CreateFrozenBrush("#FBFCFE");
    private static readonly Pen SeparatorPen = CreateFrozenPen("#E3E9F2", 1);
    private static readonly Pen SelectedPen = CreateFrozenPen("#1D4ED8", 2.4);
    private static readonly Typeface TextTypeface = new("Microsoft YaHei UI");
    private static readonly Typeface MonoTypeface = new("Consolas");

    private readonly List<CellHit> _hits = new();
    private readonly List<SignalViewModel> _subscribedSignals = new();
    private MessageViewModel? _attachedMessage;
    private SignalViewModel? _hoveredSignal;

    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message),
        typeof(MessageViewModel),
        typeof(SignalLayoutControl),
        new FrameworkPropertyMetadata(null, OnMessageChanged));

    public static readonly DependencyProperty SelectedSignalProperty = DependencyProperty.Register(
        nameof(SelectedSignal),
        typeof(SignalViewModel),
        typeof(SignalLayoutControl),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnSelectedSignalChanged));

    public SignalLayoutControl()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        Focusable = false;

        Loaded += (_, _) =>
        {
            DetachMessage();
            AttachMessage();
            InvalidateMeasure();
            InvalidateVisual();
        };
        Unloaded += (_, _) => DetachMessage();
    }

    public MessageViewModel? Message
    {
        get => (MessageViewModel?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public SignalViewModel? SelectedSignal
    {
        get => (SignalViewModel?)GetValue(SelectedSignalProperty);
        set => SetValue(SelectedSignalProperty, value);
    }

    private int ByteCount => Message == null ? 0 : Math.Clamp(Message.Dlc, 0, 64);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = LabelWidth + 8 * CellWidth + 8;
        var height = HeaderHeight + Math.Max(1, ByteCount) * RowHeight + 12;
        return new Size(width, Math.Max(80, height));
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        _hits.Clear();

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var byteCount = ByteCount;

        if (Message == null || byteCount == 0)
        {
            DrawCenteredHint(dc, "选择一条报文以查看信号位布局", pixelsPerDip);
            return;
        }

        DrawGrid(dc, byteCount, pixelsPerDip);

        var signals = Message.Signals.Where(signal => signal.Length > 0).ToList();
        if (signals.Count == 0)
        {
            DrawCenteredHint(dc, "此报文尚未定义信号", pixelsPerDip);
            return;
        }

        foreach (var signal in signals)
            DrawSignal(dc, signal, byteCount, pixelsPerDip, ReferenceEquals(signal, SelectedSignal));

        if (SelectedSignal != null && signals.Contains(SelectedSignal))
            DrawSelectionOutline(dc, SelectedSignal, byteCount);
    }

    private void DrawGrid(DrawingContext dc, int byteCount, double pixelsPerDip)
    {
        var contentWidth = LabelWidth + 8 * CellWidth + 8;

        dc.DrawRectangle(HeaderBandBrush, null, new Rect(0, 0, contentWidth, HeaderHeight));
        dc.DrawLine(SeparatorPen, new Point(0, HeaderHeight), new Point(contentWidth, HeaderHeight));

        var bitLabel = CreateText("BIT", MonoTypeface, 10.5, HeaderTextBrush, pixelsPerDip);
        dc.DrawText(bitLabel, new Point(10, 10));

        for (var bit = 7; bit >= 0; bit--)
        {
            var x = LabelWidth + (7 - bit) * CellWidth + CellWidth / 2;
            var text = CreateText(bit.ToString(CultureInfo.InvariantCulture), MonoTypeface, 11, HeaderTextBrush, pixelsPerDip);
            dc.DrawText(text, new Point(x - text.Width / 2, 9));
        }

        for (var byteIndex = 0; byteIndex < byteCount; byteIndex++)
        {
            var rowY = HeaderHeight + byteIndex * RowHeight;

            if (byteIndex % 2 == 1)
                dc.DrawRectangle(RowBandBrush, null, new Rect(0, rowY, contentWidth, RowHeight));

            var label = CreateText($"B{byteIndex}", MonoTypeface, 12, LabelTextBrush, pixelsPerDip);
            dc.DrawText(label, new Point(10, rowY + (RowHeight - label.Height) / 2));

            for (var bit = 7; bit >= 0; bit--)
            {
                var rect = CellRect(byteIndex, bit);
                var slot = new Rect(
                    rect.X + SlotPadding,
                    rect.Y + SlotPadding,
                    rect.Width - SlotPadding * 2,
                    rect.Height - SlotPadding * 2);

                dc.DrawRoundedRectangle(EmptyCellBrush, EmptyCellPen, slot, 6, 6);

                var number = byteIndex * 8 + bit;
                var text = CreateText(number.ToString(CultureInfo.InvariantCulture), MonoTypeface, 10, GridTextBrush, pixelsPerDip);
                dc.DrawText(text, new Point(
                    slot.X + slot.Width / 2 - text.Width / 2,
                    slot.Y + slot.Height / 2 - text.Height / 2));
            }
        }

        dc.DrawLine(SeparatorPen, new Point(LabelWidth - 4, 0), new Point(LabelWidth - 4, HeaderHeight + byteCount * RowHeight));
    }

    private void DrawSignal(
        DrawingContext dc,
        SignalViewModel signal,
        int byteCount,
        double pixelsPerDip,
        bool selected)
    {
        var baseColor = signal.AccentBrush is SolidColorBrush solid ? solid.Color : Colors.SteelBlue;
        var fill = new SolidColorBrush(BlendWithWhite(baseColor, selected ? 0.62 : 0.8));
        var border = new Pen(new SolidColorBrush(baseColor), 1.1);
        var textBrush = new SolidColorBrush(Shade(baseColor, 0.62));
        fill.Freeze();
        border.Freeze();
        textBrush.Freeze();

        var byByte = new Dictionary<int, List<int>>();
        foreach (var cell in EnumerateCells(signal))
        {
            if (cell.Byte < 0 || cell.Byte >= byteCount || cell.Bit < 0 || cell.Bit > 7)
                continue;

            if (!byByte.TryGetValue(cell.Byte, out var bits))
                byByte[cell.Byte] = bits = new List<int>();
            bits.Add(cell.Bit);
            _hits.Add(new CellHit(CellRect(cell.Byte, cell.Bit), signal));
        }

        foreach (var (byteIndex, bits) in byByte)
        {
            var minBit = bits.Max();
            var maxBit = bits.Min();
            var leftCell = CellRect(byteIndex, minBit);
            var rightCell = CellRect(byteIndex, maxBit);
            var run = new Rect(
                leftCell.X + SlotPadding,
                leftCell.Y + SlotPadding,
                rightCell.Right - leftCell.X - SlotPadding * 2,
                leftCell.Height - SlotPadding * 2);

            dc.DrawRoundedRectangle(fill, border, run, 5, 5);

            if (run.Width < 26)
                continue;

            var text = CreateText(signal.Name, TextTypeface, 10.5, textBrush, pixelsPerDip);
            text.MaxTextWidth = Math.Max(0, run.Width - 10);
            text.MaxTextHeight = Math.Max(0, run.Height - 2);
            text.Trimming = TextTrimming.CharacterEllipsis;
            dc.PushClip(new RectangleGeometry(run));
            dc.DrawText(text, new Point(run.X + 5, run.Y + (run.Height - text.Height) / 2));
            dc.Pop();
        }
    }

    private void DrawSelectionOutline(DrawingContext dc, SignalViewModel signal, int byteCount)
    {
        foreach (var cell in EnumerateCells(signal))
        {
            if (cell.Byte < 0 || cell.Byte >= byteCount || cell.Bit < 0 || cell.Bit > 7)
                continue;

            var rect = CellRect(cell.Byte, cell.Bit);
            var slot = new Rect(
                rect.X + SlotPadding,
                rect.Y + SlotPadding,
                rect.Width - SlotPadding * 2,
                rect.Height - SlotPadding * 2);
            dc.DrawRoundedRectangle(null, SelectedPen, slot, 5, 5);
        }
    }

    private void DrawCenteredHint(DrawingContext dc, string message, double pixelsPerDip)
    {
        var text = CreateText(message, TextTypeface, 12, HeaderTextBrush, pixelsPerDip);
        var x = Math.Max(0, (RenderSize.Width - text.Width) / 2);
        var y = Math.Max(0, (RenderSize.Height - text.Height) / 2);
        dc.DrawText(text, new Point(x, y));
    }

    private static Rect CellRect(int byteIndex, int bit) =>
        new(
            LabelWidth + (7 - bit) * CellWidth,
            HeaderHeight + byteIndex * RowHeight,
            CellWidth,
            RowHeight);

    private static IEnumerable<SignalCell> EnumerateCells(SignalViewModel signal)
    {
        var length = Math.Max(0, signal.Length);
        var start = signal.StartBit;

        if (signal.ByteOrder == DbcByteOrder.LittleEndian)
        {
            for (var index = 0; index < length; index++)
            {
                var bit = start + index;
                yield return new SignalCell(bit / 8, bit % 8);
            }
        }
        else
        {
            var bit = start;
            for (var index = 0; index < length; index++)
            {
                yield return new SignalCell(bit / 8, bit % 8);
                bit = bit % 8 == 0 ? bit + 15 : bit - 1;
            }
        }
    }

    private static FormattedText CreateText(
        string text,
        Typeface typeface,
        double size,
        Brush brush,
        double pixelsPerDip) =>
        new(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            brush,
            pixelsPerDip);

    private static Color BlendWithWhite(Color color, double whiteness) =>
        Color.FromRgb(
            (byte)(color.R + (255 - color.R) * whiteness),
            (byte)(color.G + (255 - color.G) * whiteness),
            (byte)(color.B + (255 - color.B) * whiteness));

    private static Color Shade(Color color, double factor) =>
        Color.FromRgb(
            (byte)(color.R * factor),
            (byte)(color.G * factor),
            (byte)(color.B * factor));

    private static Brush CreateFrozenBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(string color, double thickness)
    {
        var pen = new Pen(CreateFrozenBrush(color), thickness);
        pen.Freeze();
        return pen;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var hit = FindHit(e.GetPosition(this));
        if (hit?.Signal != null)
        {
            SetCurrentValue(SelectedSignalProperty, hit.Value.Signal);
            e.Handled = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = FindHit(e.GetPosition(this));
        var signal = hit?.Signal;

        if (!ReferenceEquals(signal, _hoveredSignal))
        {
            _hoveredSignal = signal;
            Cursor = signal == null ? Cursors.Arrow : Cursors.Hand;
            ToolTip = signal == null
                ? null
                : $"{signal.Name}\n起始位 {signal.StartBit} · 长度 {signal.Length} bit\n" +
                  $"{(signal.ByteOrder == DbcByteOrder.LittleEndian ? "Intel（小端）" : "Motorola（大端）")}";
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        Cursor = Cursors.Arrow;
        ToolTip = null;
        _hoveredSignal = null;
    }

    private CellHit? FindHit(Point point)
    {
        for (var index = _hits.Count - 1; index >= 0; index--)
        {
            if (_hits[index].Rect.Contains(point))
                return _hits[index];
        }

        return null;
    }

    private static void OnMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SignalLayoutControl)d;
        control.DetachMessage();
        if (control.IsLoaded)
            control.AttachMessage();
        control.InvalidateMeasure();
        control.InvalidateVisual();
    }

    private static void OnSelectedSignalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SignalLayoutControl)d).InvalidateVisual();

    private void AttachMessage()
    {
        _attachedMessage = Message;
        if (_attachedMessage == null)
            return;

        _attachedMessage.PropertyChanged += OnMessagePropertyChanged;
        _attachedMessage.Signals.CollectionChanged += OnSignalsChanged;
        SubscribeSignals();
    }

    private void DetachMessage()
    {
        if (_attachedMessage != null)
        {
            _attachedMessage.PropertyChanged -= OnMessagePropertyChanged;
            _attachedMessage.Signals.CollectionChanged -= OnSignalsChanged;
        }

        _attachedMessage = null;
        UnsubscribeSignals();
    }

    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MessageViewModel.Dlc))
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    private void OnSignalsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UnsubscribeSignals();
        SubscribeSignals();
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void SubscribeSignals()
    {
        if (_attachedMessage == null)
            return;

        foreach (var signal in _attachedMessage.Signals)
        {
            if (_subscribedSignals.Contains(signal))
                continue;

            signal.PropertyChanged += OnSignalPropertyChanged;
            _subscribedSignals.Add(signal);
        }
    }

    private void UnsubscribeSignals()
    {
        foreach (var signal in _subscribedSignals)
            signal.PropertyChanged -= OnSignalPropertyChanged;
        _subscribedSignals.Clear();
    }

    private void OnSignalPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SignalViewModel.StartBit)
            or nameof(SignalViewModel.Length)
            or nameof(SignalViewModel.ByteOrder)
            or nameof(SignalViewModel.Name)
            or nameof(SignalViewModel.AccentBrush))
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    private readonly record struct SignalCell(int Byte, int Bit);

    private readonly record struct CellHit(Rect Rect, SignalViewModel? Signal);
}
