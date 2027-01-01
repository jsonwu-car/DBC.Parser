using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Project.DBC.Parser.Gui.Data;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Controls;

public sealed class BitMatrixControl : FrameworkElement
{
    private const double LabelWidth = 96;
    private const double HeaderHeight = 44;

    private static readonly Typeface Arial = new("Arial");
    private static readonly Typeface ArialBold = new(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Typeface ArialSemiBold = new(new FontFamily("Arial"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush HeaderBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C4C4C4")));
    private static readonly Brush RowLabelBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BDBDBD")));
    private static readonly Brush WhiteBrush = Freeze(new SolidColorBrush(Colors.White));
    private static readonly Brush HeaderTextBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#222222")));
    private static readonly Brush LabelTextBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#222222")));
    private static readonly Brush BitNumberBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B0B0B0")));
    private static readonly Pen HeaderBorderPen = FreezePen("#808080", 1);
    private static readonly Pen RowLabelBorderPen = FreezePen("#808080", 1);
    private static readonly Pen RowLabelBottomPen = FreezePen("#8C8C8C", 1);
    private static readonly Pen CellRightPen = FreezePen("#CFCFCF", 1);
    private static readonly Pen CellBottomPen = FreezePen("#BDBDBD", 1);
    private static readonly Pen SegmentBottomPen = FreezePen("#29000000", 1);
    private static readonly Pen SegmentLinePen = FreezePen("#8CC41E1E", 1);
    private static readonly Pen ConflictStripePen = FreezePen("#38CC0000", 2.2);
    private static readonly Pen SelectedBluePen = FreezePen("#1B3F8B", 2.4);
    private static readonly Pen SelectedWhitePen = FreezePen("#99FFFFFF", 1.6);
    private static readonly Pen SelectedRedPen = FreezePen("#CC0000", 2.4);
    private static readonly Brush RedArrowBrush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D02020")));
    private static readonly Brush SegmentNameBrush = Freeze(new SolidColorBrush(Color.FromArgb(224, 20, 24, 34)));
    private static readonly Brush SegmentTagBrush = Freeze(new SolidColorBrush(Color.FromArgb(217, 255, 255, 255)));

    private readonly List<SegmentHit> _hits = new();
    private DragState? _drag;
    private DbcSignal? _lastTapSignal;
    private DateTime _lastTapTime;

    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(DbcMessage), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure, OnInputsChanged));

    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document), typeof(DbcDocument), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public static readonly DependencyProperty SelectedSignalProperty = DependencyProperty.Register(
        nameof(SelectedSignal), typeof(DbcSignal), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public static readonly DependencyProperty SignalsProperty = DependencyProperty.Register(
        nameof(Signals), typeof(IReadOnlyList<DbcSignal>), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public static readonly DependencyProperty InvertBitsProperty = DependencyProperty.Register(
        nameof(InvertBits), typeof(bool), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public static readonly DependencyProperty ShowBitNumbersProperty = DependencyProperty.Register(
        nameof(ShowBitNumbers), typeof(bool), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public static readonly DependencyProperty LayoutVersionProperty = DependencyProperty.Register(
        nameof(LayoutVersion), typeof(int), typeof(BitMatrixControl),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender, OnInputsChanged));

    public event Action<DbcSignal>? SignalSelected;
    public event Action<DbcSignal>? SignalEditRequested;
    public event Action<DbcSignal>? DragStarted;
    public event Action<DbcSignal, int>? DragMovePreview;
    public event Action<DbcSignal, bool, bool, int>? DragCompleted;
    public event Action<int>? StepKeyRequested;

    public BitMatrixControl()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        Focusable = true;
    }

    public DbcMessage? Message
    {
        get => (DbcMessage?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public DbcDocument? Document
    {
        get => (DbcDocument?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public DbcSignal? SelectedSignal
    {
        get => (DbcSignal?)GetValue(SelectedSignalProperty);
        set => SetValue(SelectedSignalProperty, value);
    }

    public IReadOnlyList<DbcSignal>? Signals
    {
        get => (IReadOnlyList<DbcSignal>?)GetValue(SignalsProperty);
        set => SetValue(SignalsProperty, value);
    }

    public bool InvertBits
    {
        get => (bool)GetValue(InvertBitsProperty);
        set => SetValue(InvertBitsProperty, value);
    }

    public bool ShowBitNumbers
    {
        get => (bool)GetValue(ShowBitNumbersProperty);
        set => SetValue(ShowBitNumbersProperty, value);
    }

    public int LayoutVersion
    {
        get => (int)GetValue(LayoutVersionProperty);
        set => SetValue(LayoutVersionProperty, value);
    }

    public bool IsDragging => _drag is not null;

    private static void OnInputsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BitMatrixControl)d;
        control.InvalidateMeasure();
        control.InvalidateVisual();
    }

    private static double RowHeight(int dlc) => dlc <= 8 ? 54 : dlc <= 16 ? 46 : 40;

    protected override Size MeasureOverride(Size availableSize)
    {
        var dlc = Message?.Dlc ?? 0;
        var width = double.IsInfinity(availableSize.Width) ? 820 : Math.Max(820, availableSize.Width);
        var height = HeaderHeight + Math.Max(0, dlc) * RowHeight(Math.Max(1, dlc));
        return new Size(width, height);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        _hits.Clear();
        var msg = Message;
        var dlc = msg?.Dlc ?? 0;
        if (msg is null || dlc <= 0)
            return;

        var ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var totalWidth = Math.Max(820, RenderSize.Width);
        var totalHeight = HeaderHeight + dlc * RowHeight(dlc);
        var rowH = RowHeight(dlc);
        var bodyWidth = totalWidth - LabelWidth;
        var cellWidth = bodyWidth / 8.0;

        // Background
        dc.DrawRectangle(HeaderBrush, null, new Rect(0, 0, totalWidth, HeaderHeight));
        dc.DrawRectangle(WhiteBrush, null, new Rect(0, HeaderHeight, totalWidth, totalHeight - HeaderHeight));

        // Header bit columns
        var headBits = InvertBits ? new[] { 0, 1, 2, 3, 4, 5, 6, 7 } : new[] { 7, 6, 5, 4, 3, 2, 1, 0 };
        for (var col = 0; col < 8; col++)
        {
            var x = LabelWidth + col * cellWidth;
            dc.DrawLine(HeaderBorderPen, new Point(x + cellWidth, 0), new Point(x + cellWidth, HeaderHeight));
            dc.DrawLine(HeaderBorderPen, new Point(x, HeaderHeight - 0.5), new Point(x + cellWidth, HeaderHeight - 0.5));
            var text = CreateText(headBits[col].ToString(CultureInfo.InvariantCulture), Arial, 13, HeaderTextBrush, ppd);
            dc.DrawText(text, new Point(x + cellWidth / 2 - text.Width / 2, HeaderHeight / 2 - text.Height / 2));
        }

        dc.DrawLine(HeaderBorderPen, new Point(LabelWidth - 0.5, 0), new Point(LabelWidth - 0.5, HeaderHeight));

        // Rows
        for (var byteIndex = 0; byteIndex < dlc; byteIndex++)
        {
            var y = HeaderHeight + byteIndex * rowH;
            dc.DrawRectangle(RowLabelBrush, null, new Rect(0, y, LabelWidth, rowH));
            dc.DrawLine(RowLabelBorderPen, new Point(LabelWidth - 0.5, y), new Point(LabelWidth - 0.5, y + rowH));
            dc.DrawLine(RowLabelBottomPen, new Point(0, y + rowH - 0.5), new Point(totalWidth, y + rowH - 0.5));
            var label = CreateText(byteIndex.ToString(CultureInfo.InvariantCulture), Arial, 12, LabelTextBrush, ppd);
            dc.DrawText(label, new Point(LabelWidth / 2 - label.Width / 2, y + rowH / 2 - label.Height / 2));

            for (var col = 0; col < 8; col++)
            {
                var x = LabelWidth + col * cellWidth;
                dc.DrawLine(CellRightPen, new Point(x + cellWidth - 0.5, y), new Point(x + cellWidth - 0.5, y + rowH));
                dc.DrawLine(CellBottomPen, new Point(x, y + rowH - 0.5), new Point(x + cellWidth, y + rowH - 0.5));
                if (!ShowBitNumbers)
                    continue;
                var bit = byteIndex * 8 + (InvertBits ? col : 7 - col);
                var bitText = CreateText(bit.ToString(CultureInfo.InvariantCulture), Arial, 10, BitNumberBrush, ppd);
                dc.DrawText(bitText, new Point(x + cellWidth / 2 - bitText.Width / 2, y + rowH / 2 - bitText.Height / 2));
            }
        }

        // Segments
        var signals = Signals ?? msg.Signals;
        var visible = signals.Where(s => s.Length > 0).ToList();
        var selected = SelectedSignal;
        var ordered = visible.Where(s => !ReferenceEquals(s, selected)).Concat(visible.Where(s => ReferenceEquals(s, selected))).ToList();
        var layout = BitLayoutHelper.AnalyzeLayout(msg);

        foreach (var sig in ordered)
        {
            var isSelected = ReferenceEquals(sig, selected);
            var conflict = layout.ConflictMap.ContainsKey(sig.Name) || layout.OutOfRange.ContainsKey(sig.Name);
            var baseColor = SignalColorPalette.ColorOf(Document, sig);
            var bgColor = SignalColorPalette.BlendWithWhite(baseColor, isSelected ? 0.28 : 0.4);
            var bgBrush = Freeze(new SolidColorBrush(bgColor));

            var byByte = new SortedDictionary<int, List<int>>();
            foreach (var bit in BitLayoutHelper.SignalBits(sig))
            {
                if (bit < 0 || bit >= dlc * 8)
                    continue;
                var byteIndex = bit / 8;
                var bitIndex = bit % 8;
                if (!byByte.TryGetValue(byteIndex, out var list))
                    byByte[byteIndex] = list = new List<int>();
                list.Add(bitIndex);
            }

            foreach (var (byteIndex, bits) in byByte)
            {
                var cols = bits.Select(b => InvertBits ? b : 7 - b).ToList();
                var cMin = cols.Min();
                var cMax = cols.Max();
                var rect = new Rect(
                    LabelWidth + cMin / 8.0 * bodyWidth,
                    HeaderHeight + byteIndex * rowH,
                    (cMax - cMin + 1) / 8.0 * bodyWidth,
                    rowH);
                _hits.Add(new SegmentHit(rect, sig));
                DrawSegment(dc, rect, sig, bgBrush, isSelected, conflict, ppd);
            }
        }
    }

    private static void DrawSegment(DrawingContext dc, Rect rect, DbcSignal sig, Brush bgBrush, bool selected, bool conflict, double ppd)
    {
        dc.PushClip(new RectangleGeometry(rect));
        dc.DrawRectangle(bgBrush, null, rect);
        if (conflict)
        {
            for (var x = rect.Left - rect.Height; x < rect.Right + rect.Height; x += 8)
                dc.DrawLine(ConflictStripePen, new Point(x, rect.Bottom), new Point(x + rect.Height, rect.Top));
        }

        dc.DrawLine(SegmentBottomPen, new Point(rect.Left, rect.Bottom - 0.5), new Point(rect.Right, rect.Bottom - 0.5));

        var name = CreateText(sig.Name, ArialSemiBold, 11.5, SegmentNameBrush, ppd);
        name.MaxTextWidth = Math.Max(0, rect.Width - 8);
        name.MaxLineCount = 1;
        name.Trimming = TextTrimming.CharacterEllipsis;
        dc.DrawText(name, new Point(rect.Left + 4, rect.Top + 3));

        var lsb = CreateText("lsb", Arial, 9.5, SegmentTagBrush, ppd);
        var msb = CreateText("msb", Arial, 9.5, SegmentTagBrush, ppd);
        var tagY = rect.Bottom - 7 - Math.Max(lsb.Height, msb.Height);
        dc.DrawText(lsb, new Point(rect.Left + 9, tagY));
        dc.DrawText(msb, new Point(rect.Right - 9 - msb.Width, tagY));
        dc.DrawLine(SegmentLinePen, new Point(rect.Left + 5, rect.Bottom - 4), new Point(rect.Right - 5, rect.Bottom - 4));

        var leftTriangle = new StreamGeometry();
        using (var ctx = leftTriangle.Open())
        {
            ctx.BeginFigure(new Point(rect.Left, rect.Bottom - 8), true, true);
            ctx.LineTo(new Point(rect.Left, rect.Bottom), true, false);
            ctx.LineTo(new Point(rect.Left + 6, rect.Bottom), true, false);
        }
        leftTriangle.Freeze();
        dc.DrawGeometry(RedArrowBrush, null, leftTriangle);

        var rightTriangle = new StreamGeometry();
        using (var ctx = rightTriangle.Open())
        {
            ctx.BeginFigure(new Point(rect.Right, rect.Bottom - 8), true, true);
            ctx.LineTo(new Point(rect.Right, rect.Bottom), true, false);
            ctx.LineTo(new Point(rect.Right - 6, rect.Bottom), true, false);
        }
        rightTriangle.Freeze();
        dc.DrawGeometry(RedArrowBrush, null, rightTriangle);
        dc.Pop();

        if (!selected)
            return;
        if (conflict)
        {
            dc.DrawRectangle(null, SelectedRedPen, new Rect(rect.Left + 1.2, rect.Top + 1.2, Math.Max(0, rect.Width - 2.4), Math.Max(0, rect.Height - 2.4)));
        }
        else
        {
            dc.DrawRectangle(null, SelectedBluePen, new Rect(rect.Left + 1.2, rect.Top + 1.2, Math.Max(0, rect.Width - 2.4), Math.Max(0, rect.Height - 2.4)));
            dc.DrawRectangle(null, SelectedWhitePen, new Rect(rect.Left + 3.4, rect.Top + 3.4, Math.Max(0, rect.Width - 6.8), Math.Max(0, rect.Height - 6.8)));
        }
    }

    private static FormattedText CreateText(string text, Typeface typeface, double size, Brush brush, double ppd) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, size, brush, ppd);

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        if (freezable.CanFreeze)
            freezable.Freeze();
        return freezable;
    }

    private static Pen FreezePen(string hex, double thickness)
    {
        var brush = Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)));
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private SegmentHit? HitTest(Point point)
    {
        for (var i = _hits.Count - 1; i >= 0; i--)
        {
            if (_hits[i].Rect.Contains(point))
                return _hits[i];
        }

        return null;
    }

    private CellPosition? PointToCell(Point point)
    {
        var msg = Message;
        if (msg is null || msg.Dlc <= 0)
            return null;
        var rowH = RowHeight(msg.Dlc);
        var totalWidth = Math.Max(820, RenderSize.Width);
        var cellWidth = (totalWidth - LabelWidth) / 8.0;
        if (cellWidth <= 0 || rowH <= 0)
            return null;
        var col = Math.Clamp((int)Math.Floor((point.X - LabelWidth) / cellWidth), 0, 7);
        var row = Math.Clamp((int)Math.Floor((point.Y - HeaderHeight) / rowH), 0, msg.Dlc - 1);
        var numeric = row * 8 + (InvertBits ? col : 7 - col);
        return new CellPosition(row, col, numeric);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var hit = HitTest(e.GetPosition(this));
        if (hit is null)
            return;
        var msg = Message;
        if (msg is null)
            return;
        Focus();
        var sig = hit.Value.Signal;
        SignalSelected?.Invoke(sig);
        var cell = PointToCell(e.GetPosition(this));
        var offset = 0;
        if (cell is not null)
        {
            var bits = BitLayoutHelper.SignalBits(sig);
            var found = bits.IndexOf(cell.Value.Numeric);
            if (found >= 0)
                offset = found;
        }

        _drag = new DragState
        {
            Signal = sig,
            Offset = offset,
            OrigStart = sig.StartBit,
            StartPoint = e.GetPosition(this)
        };
        CaptureMouse();
        Cursor = Cursors.SizeAll;
        DragStarted?.Invoke(sig);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = e.GetPosition(this);
        if (_drag is not null)
        {
            if (!_drag.Moved && (point - _drag.StartPoint).Length >= 3)
                _drag.Moved = true;
            if (!_drag.Moved)
                return;
            var cell = PointToCell(point);
            if (cell is null || Message is null)
                return;
            var sig = _drag.Signal;
            var newStart = cell.Value.Numeric - _drag.Offset;
            var total = Message.Dlc * 8;
            if (newStart != sig.StartBit && BitLayoutHelper.BitsInRange(sig, newStart, sig.Length, total))
            {
                DragMovePreview?.Invoke(sig, newStart);
                InvalidateVisual();
            }

            return;
        }

        var hit = HitTest(point);
        if (hit is not null)
        {
            Cursor = Cursors.Hand;
            var sig = hit.Value.Signal;
            var mux = sig.IsMultiplexed ? $" - m{sig.MultiplexValue}" : sig.IsMultiplexor ? " - M" : string.Empty;
            var order = sig.ByteOrder == DbcByteOrder.LittleEndian ? "Intel" : "Motorola";
            var tip = $"{sig.Name} - {sig.StartBit}|{sig.Length} - {order}{mux}";
            if (!Equals(ToolTip, tip))
                ToolTip = tip;
        }
        else
        {
            Cursor = Cursors.Arrow;
            if (ToolTip is not null)
                ToolTip = null;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        var drag = _drag;
        if (drag is null)
            return;
        _drag = null;
        ReleaseMouseCapture();
        Cursor = Cursors.Arrow;
        e.Handled = true;
        if (drag.Moved)
        {
            DragCompleted?.Invoke(drag.Signal, true, false, drag.OrigStart);
            return;
        }

        DragCompleted?.Invoke(drag.Signal, false, false, drag.OrigStart);
        var now = DateTime.UtcNow;
        if (ReferenceEquals(_lastTapSignal, drag.Signal) && (now - _lastTapTime).TotalMilliseconds < 420)
        {
            _lastTapSignal = null;
            SignalEditRequested?.Invoke(drag.Signal);
        }
        else
        {
            _lastTapSignal = drag.Signal;
            _lastTapTime = now;
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_drag is null)
            return;
        var drag = _drag;
        _drag = null;
        Cursor = Cursors.Arrow;
        DragCompleted?.Invoke(drag.Signal, true, true, drag.OrigStart);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_drag is not null)
            return;
        Cursor = Cursors.Arrow;
        ToolTip = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_drag is not null && e.Key == Key.Escape)
        {
            var drag = _drag;
            _drag = null;
            ReleaseMouseCapture();
            Cursor = Cursors.Arrow;
            DragCompleted?.Invoke(drag.Signal, true, true, drag.OrigStart);
            e.Handled = true;
            return;
        }

        if (_drag is not null)
            return;
        var delta = e.Key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -8,
            Key.Down => 8,
            _ => (int?)null
        };
        if (delta is null)
            return;
        StepKeyRequested?.Invoke(delta.Value);
        e.Handled = true;
    }

    private readonly record struct SegmentHit(Rect Rect, DbcSignal Signal);
    private readonly record struct CellPosition(int Row, int Col, int Numeric);

    private sealed class DragState
    {
        public DbcSignal Signal { get; init; } = null!;
        public int Offset { get; init; }
        public int OrigStart { get; init; }
        public Point StartPoint { get; init; }
        public bool Moved { get; set; }
    }
}
