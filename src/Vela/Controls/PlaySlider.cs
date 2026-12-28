using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Vela.Controls;

/// <summary>进度条：显示已播放、缓存、章节刻度和 A-B 循环区间。</summary>
public sealed class PlaySlider : Control
{
    double _pos, _dur, _cache; double? _a, _b, _hover; double[] _marks = [];
    bool _drag; double _dragTime;
    /// <summary>参数：目标时间、是否为松手后的最终位置。</summary>
    public event Action<double, bool>? Seek;
    /// <summary>参数：悬停时间（离开为 null）、控件内 X 坐标。</summary>
    public event Action<double?, double>? Hover;
    public bool Dragging => _drag;
    const double Pad = 0;

    static readonly IBrush Track = new SolidColorBrush(Colors.White, 0.22), Cache = new SolidColorBrush(Colors.White, 0.22),
        Mark = new SolidColorBrush(Colors.Black, 0.65), Loop = new SolidColorBrush(Color.Parse("#FFB454"));

    public PlaySlider() { Height = 14; Cursor = new Cursor(StandardCursorType.Hand); }

    public void Update(double pos, double dur, double cache, double? a, double? b)
    {
        _pos = pos; _dur = dur; _cache = cache; _a = a; _b = b;
        InvalidateVisual();
    }
    public void SetChapters(IEnumerable<double> times) { _marks = times.Where(t => t > 0).ToArray(); InvalidateVisual(); }

    double X(double t) => Pad + (_dur > 0 ? Math.Clamp(t / _dur, 0, 1) : 0) * Math.Max(1, Bounds.Width - 2 * Pad);
    double T(double x) => _dur * Math.Clamp((x - Pad) / Math.Max(1, Bounds.Width - 2 * Pad), 0, 1);

    public override void Render(DrawingContext c)
    {
        c.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        double mid = Bounds.Height / 2, h = _drag || _hover != null ? 5 : 3, end = Bounds.Width - Pad;
        void Bar(IBrush b, double x0, double x1) { if (x1 > x0) c.DrawRectangle(b, null, new Rect(x0, mid - h / 2, x1 - x0, h), h / 2, h / 2); }
        Bar(Track, Pad, end);
        if (_dur <= 0) return;
        double p = X(_drag ? _dragTime : _pos);
        if (_cache > _pos) Bar(Cache, p, X(_cache));
        Bar(Vela.Views.Ui.Accent, Pad, p);
        foreach (var m in _marks) c.FillRectangle(Mark, new Rect(X(m) - 1, mid - h / 2, 2, h));
        if (_a is { } a)
        {
            var bx = X(_b ?? a);
            if (_b != null) c.FillRectangle(Loop, new Rect(X(a), mid + h / 2 + 2, Math.Max(1, bx - X(a)), 2));
            c.FillRectangle(Loop, new Rect(X(a) - 1, mid - 7, 2, 14));
            if (_b != null) c.FillRectangle(Loop, new Rect(bx - 1, mid - 7, 2, 14));
        }
        if (_drag || _hover != null) c.DrawEllipse(Brushes.White, null, new Point(Math.Clamp(p, 6, Math.Max(6, end - 6)), mid), 6, 6);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (_dur <= 0 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _drag = true; e.Pointer.Capture(this); e.Handled = true;
        _dragTime = T(e.GetPosition(this).X);
        Seek?.Invoke(_dragTime, false); InvalidateVisual();
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var x = Math.Clamp(e.GetPosition(this).X, Pad, Math.Max(Pad, Bounds.Width - Pad));
        if (_dur <= 0) return;
        _hover = T(x); Hover?.Invoke(_hover, x);
        if (_drag) { _dragTime = T(x); Seek?.Invoke(_dragTime, false); }
        InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (!_drag) return;
        _drag = false; e.Pointer.Capture(null); e.Handled = true;
        _pos = _dragTime; Seek?.Invoke(_dragTime, true); InvalidateVisual();
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { _drag = false; InvalidateVisual(); }
    protected override void OnPointerExited(PointerEventArgs e) { _hover = null; Hover?.Invoke(null, 0); InvalidateVisual(); }
}
