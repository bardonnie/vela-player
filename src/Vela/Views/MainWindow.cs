using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Vela.Controls;
using Vela.Core;
using Vela.Platform;

namespace Vela.Views;

public sealed partial class MainWindow : Window
{
    readonly Settings _s; readonly PlayerCore _p; readonly History _h; readonly Thumbnailer _thumbs = new();
    readonly VideoView _video = new();
    readonly Panel _root = new() { Background = Brushes.Black };
    // 标题栏
    readonly Border _titleBar; readonly TextBlock _title = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 13, Margin = new Thickness(12, 0) };
    readonly Button _maxBtn, _pinBtn;
    // 控制条
    readonly Border _osc; readonly PlaySlider _slider = new(); readonly TextBlock _time = TimeText(), _dur = TimeText();
    readonly Button _play, _volBtn, _fullBtn, _musicBtn, _pipBtn, _listBtn, _tuneBtn, _prevBtn, _nextBtn; readonly Slider _vol;
    readonly TextBlock _trackTitle = new() { FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center }, _trackArtist = Ui.Dim("");
    readonly StackPanel _trackInfo; readonly TranslateTransform _oscMove = new();
    // 其他浮层
    readonly Border _side; readonly PlaylistPanel _list; readonly QuickPanel _quick;
    readonly Border _osd; readonly TextBlock _osdText = new() { FontSize = 15 }; readonly ProgressBar _osdBar = new() { Height = 4, MinWidth = 160, Maximum = 1, Margin = new Thickness(0, 8, 0, 2) };
    readonly Border _peek; readonly Image _peekImg = new() { Stretch = Stretch.Fill }; readonly TextBlock _peekTime = new() { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 3) };
    readonly Border _drop; readonly Control _spinner; readonly Panel _welcome = new(); readonly PathIcon _noArt = Ui.Icon(Ui.Music);
    readonly DispatcherTimer _hide, _osdHide, _click, _save;
    readonly List<Action> _whenReady = []; bool _ready;
    bool _updating, _needResize, _music, _pip, _onOsc; double? _hoverTime; double _hoverX;
    PixelPoint _savedPos; Size _savedSize; bool _savedTop;

    static TextBlock TimeText() => new() { FontSize = 12, MinWidth = 46, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, FontFeatures = [new FontFeature { Tag = "tnum", Value = 1 }] };

    public MainWindow(Settings s)
    {
        _s = s; _h = new History(AppPaths.History);
        _p = new PlayerCore(s, _h, a => Dispatcher.UIThread.Post(a));
        Title = "Vela"; Width = 960; Height = 540; MinWidth = 320; MinHeight = 180;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowDecorations = WindowDecorations.BorderOnly;
        RequestedThemeVariant = ThemeVariant.Dark; Background = Brushes.Black; Topmost = s.AlwaysOnTop;
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Vela/Assets/vela.ico")));

        // ---- 标题栏 ----
        _maxBtn = Ui.IconButton(Ui.Max, L.T("最大化", "Maximize"), ToggleMax, "caption");
        _pinBtn = Ui.IconButton(Ui.Pin, L.T("窗口置顶", "Always on top"), () => Run("@ontop"), "caption");
        var menuBtn = Ui.IconButton(Ui.Menu, L.T("菜单", "Menu"), () => OpenMenu(true), "caption");
        var caps = Ui.H(_pinBtn, Ui.IconButton(Ui.Min, L.T("最小化", "Minimize"), () => WindowState = WindowState.Minimized, "caption"), _maxBtn, Ui.IconButton(Ui.Close, L.T("关闭", "Close"), Close, "caption"));
        caps.Spacing = 0; caps.Children[^1].Classes.Add("close"); DockPanel.SetDock(caps, Dock.Right); DockPanel.SetDock(menuBtn, Dock.Left);
        _titleBar = new Border
        {
            Height = 34, VerticalAlignment = VerticalAlignment.Top, Child = new DockPanel { Children = { menuBtn, caps, _title } },
            Background = new LinearGradientBrush { StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(0, 1, RelativeUnit.Relative), GradientStops = { new(Color.Parse("#D0000000"), 0), new(Color.Parse("#60000000"), 1) } },
        };
        _titleBar.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) ToggleMax(); else if (WindowState != WindowState.FullScreen) BeginMoveDrag(e);
            e.Handled = true;
        };

        // ---- 控制条 ----
        _play = Ui.IconButton(Ui.Play, L.T("播放/暂停", "Play/Pause"), () => { if (_p.HasFile) _p.TogglePause(); else Run("@open"); }, "big");
        _prevBtn = Ui.IconButton(Ui.Prev, L.T("上一个", "Previous"), _p.Previous); _nextBtn = Ui.IconButton(Ui.Next, L.T("下一个", "Next"), _p.Next);
        _volBtn = Ui.IconButton(Ui.Vol, L.T("静音", "Mute"), () => _p.Mpv.Set("mute", !_p.Muted));
        _vol = new Slider { Width = 90, Minimum = 0, Maximum = Math.Max(100, s.MaxVolume), Focusable = false, VerticalAlignment = VerticalAlignment.Center };
        Avalonia.Automation.AutomationProperties.SetName(_vol, L.T("音量", "Volume"));
        _vol.ValueChanged += (_, e) => { if (!_updating) _p.SetVolume(e.NewValue); };
        _musicBtn = Ui.IconButton(Ui.Music, L.T("音乐模式", "Music mode"), () => Run("@music")); _pipBtn = Ui.IconButton(Ui.Pip, L.T("画中画", "Picture in picture"), () => Run("@pip"));
        _listBtn = Ui.IconButton(Ui.List, L.T("播放列表", "Playlist"), () => Run("@playlist")); _tuneBtn = Ui.IconButton(Ui.Tune, L.T("快速设置", "Quick settings"), () => Run("@quick"));
        _fullBtn = Ui.IconButton(Ui.Full, L.T("全屏", "Full screen"), () => Run("@fullscreen"));
        var left = Ui.H(_volBtn, _vol); left.Spacing = 2;
        var mid = Ui.H(_prevBtn, _play, _nextBtn); mid.Spacing = 4; mid.HorizontalAlignment = HorizontalAlignment.Center;
        var right = Ui.H(_musicBtn, _pipBtn, _listBtn, _tuneBtn, _fullBtn); right.Spacing = 0; right.HorizontalAlignment = HorizontalAlignment.Right;
        var buttons = new Grid { ColumnDefinitions = new("*,Auto,*"), Children = { left, mid, right } };
        Grid.SetColumn(mid, 1); Grid.SetColumn(right, 2);
        var seek = new Grid { ColumnDefinitions = new("Auto,*,Auto"), Children = { _time, _slider, _dur } };
        Grid.SetColumn(_slider, 1); Grid.SetColumn(_dur, 2);
        _time.Cursor = _dur.Cursor = new Cursor(StandardCursorType.Hand);
        _dur.PointerPressed += (_, e) => { _s.ShowRemaining = !_s.ShowRemaining; UpdateTime(); e.Handled = true; };
        _time.PointerPressed += (_, e) => { Run("@goto"); e.Handled = true; };
        _trackArtist.HorizontalAlignment = HorizontalAlignment.Center;
        _trackInfo = new StackPanel { Children = { _trackTitle, _trackArtist }, Margin = new Thickness(8, 4, 8, 6), IsVisible = false };
        _osc = new Border { Background = Ui.Panel, Padding = new Thickness(10, 6, 10, 8), RenderTransform = _oscMove, Child = new StackPanel { Children = { _trackInfo, buttons, seek } } };
        EnableOscDrag();
        _slider.Seek += (t, final) => { if (final || Environment.TickCount64 - _lastSeek > 80) { _lastSeek = Environment.TickCount64; _p.Seek(t, final); } };
        _slider.Hover += OnSliderHover;

        // ---- 侧栏 ----
        _list = new PlaylistPanel(_p, Run); _quick = new QuickPanel(_p, Run);
        _side = new Border { Width = 320, HorizontalAlignment = HorizontalAlignment.Right, Background = Ui.Panel, IsVisible = false };
        _side.PointerPressed += (_, e) => e.Handled = true;

        // ---- 提示、预览、拖放 ----
        _osd = new Border
        {
            Background = Ui.Panel, CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 9), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 46), IsHitTestVisible = false, IsVisible = false, Child = new StackPanel { Children = { _osdText, _osdBar } },
        };
        _peek = new Border
        {
            Background = Ui.Panel, CornerRadius = new CornerRadius(6), Padding = new Thickness(3), IsVisible = false, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = new StackPanel { Children = { _peekImg, _peekTime } },
        };
        _drop = new Border
        {
            Background = new SolidColorBrush(Colors.Black, 0.55), BorderBrush = Ui.Accent, BorderThickness = new Thickness(3), IsVisible = false, IsHitTestVisible = false,
            Child = new TextBlock { Text = L.T("松开以播放；按住 Ctrl 添加到列表", "Drop to play; hold Ctrl to add to playlist"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        _spinner = new Border
        {
            Background = Ui.Panel, CornerRadius = new CornerRadius(8), Padding = new Thickness(18, 12), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsVisible = false, IsHitTestVisible = false,
            Child = Ui.V(new TextBlock { Text = L.T("正在缓冲…", "Buffering…") }, new ProgressBar { IsIndeterminate = true, MinWidth = 120, Height = 4 }),
        };
        _noArt.Width = _noArt.Height = 90; _noArt.Foreground = new SolidColorBrush(Colors.White, 0.25); _noArt.IsVisible = false; _noArt.IsHitTestVisible = false;
        _root.Children.AddRange([_video, _noArt, _welcome, _spinner, _side, _osc, _titleBar, _peek, _osd, _drop]);
        Content = _root;
        BuildWelcome();

        // ---- 计时器 ----
        _hide = Timer(s.OscHideDelay, () => { _hide!.Stop(); SetChrome(false); });
        _osdHide = Timer(1.6, () => { _osdHide!.Stop(); _osd.IsVisible = false; });
        _click = Timer(0.26, () => { _click!.Stop(); SingleClick(); });
        _save = Timer(15, () => { if (!_p.Paused) _p.SavePosition(); }); _save.Start();

        // ---- 事件 ----
        _video.Attach(_p.Mpv);
        _video.RenderReady += () => { if (_ready) _p.Mpv.Set("vid", "auto"); Ready(); };
        _video.RenderFailed += m => { ShowOsd(L.T("视频输出初始化失败：", "Video output failed: ") + m, null); Ready(); };
        _p.Changed += OnCoreChanged; _p.Osd += ShowOsd; _p.FileLoaded += OnFileLoaded;
        _thumbs.Ready += t => Dispatcher.UIThread.Post(() => { if (_hoverTime != null) ShowThumb(t); });
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, (_, e) => { bool ok = e.DataTransfer.Contains(DataFormat.File) || e.DataTransfer.Contains(DataFormat.Text); e.DragEffects = ok ? DragDropEffects.Copy : DragDropEffects.None; _drop.IsVisible = ok; });
        DragDrop.AddDragLeaveHandler(this, (_, _) => _drop.IsVisible = false);
        DragDrop.AddDropHandler(this, OnDrop);
        _root.PointerPressed += OnRootPressed; _root.PointerMoved += OnRootMoved; _root.PointerReleased += OnRootReleased; _root.PointerWheelChanged += OnWheel;
        _root.PointerExited += (_, _) => { if (!_onOsc) { _hide.Stop(); _hide.Start(); } };
        _osc.PointerEntered += (_, _) => _onOsc = true; _osc.PointerExited += (_, _) => _onOsc = false;
        SizeChanged += (_, _) => LayoutOsc();
        PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) OnStateChanged(); };
        Opened += (_, _) => _ = new MediaControls(_p, TryGetPlatformHandle()?.Handle ?? 0, a => Dispatcher.UIThread.Post(a));
        Closing += (_, _) => { if (_pip) Run("@pip"); };
        Closed += (_, _) => Shutdown();
        LayoutOsc(); UpdateAll();
    }

    long _lastSeek;
    static DispatcherTimer Timer(double sec, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) }; t.Tick += (_, _) => a(); return t; }

    void Shutdown()
    {
        _hide.Stop(); _save.Stop(); Shell.KeepAwake(false, false);
        _thumbs.Dispose();
        // 渲染上下文要先于 mpv 句柄释放：移出可视树会触发 OnOpenGlDeinit
        _root.Children.Remove(_video);
        _p.Dispose();
    }

    void Ready()
    {
        if (_ready) return;
        _ready = true;
        foreach (var a in _whenReady) a();
        _whenReady.Clear();
    }
    void WhenReady(Action a) { if (_ready) a(); else _whenReady.Add(a); }

    /// <summary>处理命令行参数：文件/URL、--append、--cmd=&lt;绑定命令&gt;。</summary>
    public void HandleArgs(string[] args) => WhenReady(() =>
    {
        var files = args.Where(a => !a.StartsWith("--")).ToList();
        if (files.Count > 0) { if (args.Contains("--append")) _p.Append(files); else _p.Open(files); }
        foreach (var a in args.Where(a => a.StartsWith("--cmd="))) Run(a[6..]);
    });

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    // ---- 状态同步到界面 ----

    void OnCoreChanged(string n)
    {
        switch (n)
        {
            case "position": UpdateTime(); break;
            case "duration": UpdateTime(); break;
            case "pause": Ui.SetIcon(_play, _p.Paused ? Ui.Play : Ui.Pause); Awake(); if (_p.Paused) SetChrome(true); break;
            case "volume" or "mute":
                _updating = true; _vol.Value = _p.Volume; _updating = false;
                Ui.SetIcon(_volBtn, _p.Muted || _p.Volume <= 0 ? Ui.Mute : Ui.Vol); break;
            case "media-title" or "metadata": UpdateTitle(); break;
            case "idle-active": UpdateIdle(); break;
            case "paused-for-cache": _spinner.IsVisible = _p.Buffering; break;
            case "chapters": _slider.SetChapters(_p.Chapters.Select(c => c.Time)); break;
            case "abloop": UpdateTime(); break;
            case "tracks": UpdateArt(); Awake(); break;
            case "first-frame": if (_needResize && _p is { Width: > 0, Height: > 0 }) { _needResize = false; if (_s.ResizeToVideo && !_music && !_pip) FitWindow(null); } break;
        }
    }

    void UpdateAll() { UpdateIdle(); UpdateTitle(); UpdateTime(); }
    void Awake() => Shell.KeepAwake(_p.HasFile && !_p.Paused, _p.HasVideo);

    void UpdateIdle()
    {
        _welcome.IsVisible = _p.Idle;
        if (_p.Idle) { BuildWelcome(); SetChrome(true); if (_music) ToggleMusic(); UpdateTime(); }
        UpdateTitle(); UpdateArt(); Awake();
    }

    void UpdateArt() => _noArt.IsVisible = _p.IsAudioOnly && !_p.HasAlbumArt;

    void UpdateTitle()
    {
        var t = _p.HasFile ? _p.Title : "";
        _title.Text = t == "" ? "Vela" : t; Title = t == "" ? "Vela" : t + " - Vela";
        string M(string k) => _p.Metadata.FirstOrDefault(m => m.Key.Equals(k, StringComparison.OrdinalIgnoreCase)).Value?.ToString() ?? "";
        _trackTitle.Text = t; _trackArtist.Text = string.Join(" · ", new[] { M("artist"), M("album") }.Where(x => x != ""));
    }

    void UpdateTime()
    {
        double d = _p.HasFile ? _p.Duration : 0, p = _p.HasFile ? _p.Position : 0;
        _time.Text = Media.Time(p); _dur.Text = _s.ShowRemaining ? Media.Time(p - d) : Media.Time(d);
        if (!_slider.Dragging) _slider.Update(p, d, _p.CacheEnd, _p.LoopA, _p.LoopB);
    }

    void OnFileLoaded()
    {
        _needResize = true;
        if (_s.AutoMusicMode && !_pip && WindowState == WindowState.Normal && _p.IsAudioOnly != _music) ToggleMusic();
        if (!_p.IsAudioOnly && !Media.IsUrl(_p.FilePath)) _thumbs.SetFile(_p.FilePath, _p.Duration); else _thumbs.SetFile("", 0);
        _p.RecordOpened(); UpdateArt(); UpdateTitle(); RestartHide();
    }

    void ShowOsd(string text, double? progress)
    {
        _osdText.Text = text; _osdBar.IsVisible = progress != null; _osdBar.Value = progress ?? 0;
        _osd.IsVisible = true; _osdHide.Stop(); _osdHide.Start();
    }

    // ---- 控制条布局与自动隐藏 ----

    void LayoutOsc()
    {
        bool floating = _s.OscStyle == "floating" && !_music && !_pip && Bounds.Width >= 600;
        double w = Bounds.Width > 0 ? Bounds.Width : Width;
        _osc.VerticalAlignment = VerticalAlignment.Bottom;
        _osc.HorizontalAlignment = floating ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        _osc.Width = floating ? 540 : double.NaN; _osc.CornerRadius = new CornerRadius(floating ? 12 : 0);
        _osc.Margin = new Thickness(0, 0, 0, floating ? 32 : 0);
        if (!floating) { _oscMove.X = _oscMove.Y = 0; } else ClampOsc();
        _vol.IsVisible = w >= 440; _tuneBtn.IsVisible = !_music && w >= 400; _fullBtn.IsVisible = !_music; _pipBtn.IsVisible = !_music || _pip; _listBtn.IsVisible = !_pip;
        _musicBtn.IsVisible = !_pip && (w >= 440 || _music);
        _trackInfo.IsVisible = _music;
        _side.Width = Math.Min(320, w);
        // 固定底栏时侧栏让出控制条高度，避免互相遮挡
        _side.Margin = new Thickness(0, 34, 0, floating ? 0 : _osc.Bounds.Height);
        _video.Margin = _noArt.Margin = new Thickness(0, 0, 0, _music ? _osc.Bounds.Height : 0);
        _maxBtn.IsVisible = _pinBtn.IsVisible = w >= 400;
        _musicBtn.Classes.Set("on", _music); _pipBtn.Classes.Set("on", _pip); _pinBtn.Classes.Set("on", Topmost);
        _listBtn.Classes.Set("on", _side.IsVisible && _side.Child == _list); _tuneBtn.Classes.Set("on", _side.IsVisible && _side.Child == _quick);
    }

    void ClampOsc()
    {
        double mx = Math.Max(0, (Bounds.Width - 540) / 2 - 8), my = Math.Max(0, Bounds.Height - _osc.Bounds.Height - 32 - 42);
        _oscMove.X = Math.Clamp(_oscMove.X, -mx, mx); _oscMove.Y = Math.Clamp(_oscMove.Y, -my, 24);
    }

    void EnableOscDrag()
    {
        Point? start = null; double ox = 0, oy = 0;
        _osc.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            if (_osc.HorizontalAlignment != HorizontalAlignment.Center || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            start = e.GetPosition(this); ox = _oscMove.X; oy = _oscMove.Y; e.Pointer.Capture(_osc);
        };
        _osc.PointerMoved += (_, e) => { if (start is { } s) { var p = e.GetPosition(this); _oscMove.X = ox + p.X - s.X; _oscMove.Y = oy + p.Y - s.Y; ClampOsc(); } };
        _osc.PointerReleased += (_, e) => { start = null; e.Pointer.Capture(null); e.Handled = true; };
        _osc.SizeChanged += (_, _) => LayoutOsc();
    }

    void SetChrome(bool on)
    {
        // 空闲、音乐模式、鼠标停在控制条或侧栏打开时保持显示
        if (!on && (_p.Idle || _onOsc || _side.IsVisible || _slider.Dragging || _menuOpen)) { RestartHide(); return; }
        _titleBar.IsVisible = on || (_music && IsPointerOver);
        _osc.IsVisible = (on || _music) && !_p.Idle;
        Cursor = on || _music ? Cursor.Default : new Cursor(StandardCursorType.None);
        if (!on) _peek.IsVisible = false;
    }
    void RestartHide() { _hide.Stop(); _hide.Interval = TimeSpan.FromSeconds(Math.Max(0.5, _s.OscHideDelay)); _hide.Start(); }

    // ---- 缩略图预览 ----

    void OnSliderHover(double? t, double x)
    {
        _hoverTime = t; _hoverX = x;
        if (t == null) { _peek.IsVisible = false; return; }
        var chap = _p.Chapters.LastOrDefault(c => c.Time <= t)?.Display;
        _peekTime.Text = Media.Time(t.Value) + (chap != null ? "  " + chap : "");
        var th = _s.ShowThumbnails ? _thumbs.Request(t.Value) : null;
        if (th != null) ShowThumb(th);
        _peekImg.IsVisible = _s.ShowThumbnails && _peekImg.Source != null && _p.HasVideo && !Media.IsUrl(_p.FilePath);
        _peek.IsVisible = true; PlacePeek();
    }

    void ShowThumb(Thumbnail t)
    {
        var b = new WriteableBitmap(new PixelSize(t.Width, t.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var l = b.Lock())
            for (int y = 0; y < t.Height; y++) System.Runtime.InteropServices.Marshal.Copy(t.Bgra, y * t.Width * 4, l.Address + y * l.RowBytes, t.Width * 4);
        _peekImg.Source = b; _peekImg.Width = t.Width * 0.8; _peekImg.Height = t.Height * 0.8; _peekImg.IsVisible = true;
        PlacePeek();
    }

    void PlacePeek()
    {
        _peek.Margin = default; // DesiredSize 包含边距，先清零
        _peek.Measure(Size.Infinity);
        var at = _slider.TranslatePoint(new Point(_hoverX, 0), _root) ?? default;
        double w = _peek.DesiredSize.Width, h = _peek.DesiredSize.Height;
        // 浮动控制条上方留出整条的高度，避免遮住按钮
        var top = _osc.TranslatePoint(default, _root)?.Y ?? at.Y;
        _peek.Margin = new Thickness(Math.Clamp(at.X - w / 2, 4, Math.Max(4, Bounds.Width - w - 4)), Math.Max(4, top - h - 6), 0, 0);
    }

    // ---- 鼠标 ----

    PointerPressedEventArgs? _press; Point _pressAt, _lastMove;

    void OnRootPressed(object? o, PointerPressedEventArgs e)
    {
        Focus();
        var k = e.GetCurrentPoint(this).Properties;
        if (k.IsRightButtonPressed) { OpenMenu(false); return; }
        if (k.IsMiddleButtonPressed) { Run("@fullscreen"); return; }
        if (!k.IsLeftButtonPressed) return;
        if (_side.IsVisible) { HideSide(); return; }
        if (e.ClickCount == 2) { _click.Stop(); _press = null; if (!_p.Idle) Run(_pip ? "@pip" : "@fullscreen"); return; }
        _press = e; _pressAt = e.GetPosition(this);
    }

    void OnRootMoved(object? o, PointerEventArgs e)
    {
        var p = e.GetPosition(this);
        // 窗口内容变化也会产生坐标不变的移动事件，忽略它们
        if (p != _lastMove) { _lastMove = p; SetChrome(true); RestartHide(); }
        if (_press != null && Point.Distance(p, _pressAt) > 4 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var pr = _press; _press = null;
            if (WindowState != WindowState.FullScreen) BeginMoveDrag(pr);
        }
    }

    void OnRootReleased(object? o, PointerReleasedEventArgs e)
    {
        if (_press == null || e.InitialPressMouseButton != MouseButton.Left) return;
        _press = null;
        if (_s.ClickAction != "none" && _p.HasFile) { _click.Stop(); _click.Start(); }
    }

    void SingleClick()
    {
        if (_s.ClickAction == "pause") _p.TogglePause();
        else if (_s.ClickAction == "osc") SetChrome(!_osc.IsVisible);
    }

    void OnWheel(object? o, PointerWheelEventArgs e)
    {
        if (!_p.HasFile || _side.IsVisible && _side.IsPointerOver) return;
        double dx = e.Delta.X, dy = e.Delta.Y;
        if (Math.Abs(dx) > Math.Abs(dy)) _p.SeekBy(-dx * _s.SeekStep);
        else if (_s.WheelAction == "seek") _p.SeekBy(dy * _s.SeekStep);
        else if (_s.WheelAction == "volume") _p.SetVolume(_p.Volume + dy * 3);
        e.Handled = true;
    }

    void OnDrop(object? o, DragEventArgs e)
    {
        _drop.IsVisible = false;
        var files = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToList() ?? [];
        if (files.Count == 0 && e.DataTransfer.TryGetText()?.Trim() is { } t && Uri.TryCreate(t, UriKind.Absolute, out var u) && u.Scheme is "http" or "https") files.Add(t);
        if (files.Count == 0) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) _p.Append(files); else _p.Open(files);
    }

    // ---- 键盘 ----

    public static string KeyName(Key k, KeyModifiers m)
    {
        var n = k switch
        {
            Key.OemComma => ",", Key.OemPeriod => ".", Key.OemOpenBrackets => "[", Key.OemCloseBrackets => "]", Key.OemPipe or Key.OemBackslash => "\\", Key.OemPlus or Key.Add => "=",
            Key.OemMinus or Key.Subtract => "-", Key.OemQuestion => "/", Key.OemSemicolon => ";", Key.OemQuotes => "'", Key.OemTilde => "`", Key.Back => "Backspace", Key.Return => "Enter", Key.Prior => "PageUp", Key.Next => "PageDown",
            >= Key.D0 and <= Key.D9 => ((int)k - (int)Key.D0).ToString(), >= Key.NumPad0 and <= Key.NumPad9 => "Num" + ((int)k - (int)Key.NumPad0), _ => k.ToString(),
        };
        return (m.HasFlag(KeyModifiers.Control) ? "Ctrl+" : "") + (m.HasFlag(KeyModifiers.Alt) ? "Alt+" : "") + (m.HasFlag(KeyModifiers.Shift) ? "Shift+" : "") + (m.HasFlag(KeyModifiers.Meta) ? "Win+" : "") + n;
    }

    void OnKey(object? o, KeyEventArgs e)
    {
        if (FocusManager?.GetFocusedElement() is TextBox) return;
        var cmd = Shortcuts.Find(_s.KeyBindings, KeyName(e.Key, e.KeyModifiers));
        if (string.IsNullOrWhiteSpace(cmd)) return;
        e.Handled = true; Run(cmd);
    }

    // ---- 窗口形态 ----

    void ToggleMax() { if (WindowState != WindowState.FullScreen) WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }

    void OnStateChanged()
    {
        bool fs = WindowState == WindowState.FullScreen;
        Ui.SetIcon(_fullBtn, fs ? Ui.UnFull : Ui.Full);
        if (WindowState == WindowState.Minimized && _s.PauseOnMinimize && !_p.Paused && _p.HasVideo) _p.TogglePause();
        LayoutOsc(); RestartHide();
    }

    /// <summary>按视频尺寸调整窗口；factor 为 null 时按原始大小但不超过屏幕的 80%。</summary>
    void FitWindow(double? factor, bool fill = false)
    {
        if (WindowState != WindowState.Normal || _p.Width <= 0 || _p.Height <= 0) return;
        var scr = Screens.ScreenFromWindow(this) ?? Screens.Primary; if (scr == null) return;
        double sc = scr.Scaling, aw = scr.WorkingArea.Width / sc, ah = scr.WorkingArea.Height / sc;
        double w = _p.Width / sc * (factor ?? 1), h = _p.Height / sc * (factor ?? 1), cap = fill ? 1 : 0.8;
        double k = Math.Min(1, Math.Min(aw * cap / w, ah * cap / h));
        if (fill) k = Math.Min(aw / w, ah / h);
        if (factor == null && !fill) k = Math.Max(k, Math.Min(1, 640 / w) == 1 ? 640 / w : k);
        w = Math.Max(MinWidth, w * k); h = Math.Max(MinHeight, h * k);
        var center = new PixelPoint(Position.X + (int)(Width * sc / 2), Position.Y + (int)(Height * sc / 2));
        Width = w; Height = h;
        var area = scr.WorkingArea;
        Position = new PixelPoint(Math.Clamp(center.X - (int)(w * sc / 2), area.X, Math.Max(area.X, area.Right - (int)(w * sc))), Math.Clamp(center.Y - (int)(h * sc / 2), area.Y, Math.Max(area.Y, area.Bottom - (int)(h * sc))));
    }

    void SaveBounds() { WindowState = WindowState.Normal; _savedPos = Position; _savedSize = new Size(Width, Height); _savedTop = Topmost; }
    void RestoreBounds() { Width = _savedSize.Width; Height = _savedSize.Height; Position = _savedPos; Topmost = _savedTop; }

    void ToggleMusic()
    {
        if (_pip) return;
        if (!_music) { SaveBounds(); HideSide(); _music = true; Width = 340; Height = 440; }
        else { _music = false; HideSide(); RestoreBounds(); }
        LayoutOsc(); SetChrome(true); RestartHide();
    }

    void TogglePip()
    {
        if (!_pip)
        {
            if (!_p.HasFile) return;
            if (_music) ToggleMusic();
            SaveBounds(); HideSide(); _pip = true; Topmost = true;
            var scr = Screens.ScreenFromWindow(this) ?? Screens.Primary; double sc = scr?.Scaling ?? 1;
            double w = 400, h = _p.Width > 0 ? Math.Clamp(w * _p.Height / _p.Width, MinHeight, 500) : 225;
            Width = w; Height = h;
            if (scr != null) Position = new PixelPoint(scr.WorkingArea.Right - (int)((w + 20) * sc), scr.WorkingArea.Bottom - (int)((h + 20) * sc));
        }
        else { _pip = false; RestoreBounds(); }
        LayoutOsc(); RestartHide();
    }

    void ShowSide(Control c)
    {
        if (_side.IsVisible && _side.Child == c) { HideSide(); return; }
        _side.Child = c; _side.IsVisible = true; SetChrome(true); LayoutOsc();
    }
    void HideSide() { _side.IsVisible = false; LayoutOsc(); RestartHide(); }

    // ---- 欢迎页 ----

    void BuildWelcome()
    {
        _welcome.Children.Clear();
        _welcome.Background = new SolidColorBrush(Color.Parse("#1D1F23"));
        var logo = new Image { Width = 84, Height = 84, Source = new Bitmap(AssetLoader.Open(new Uri("avares://Vela/Assets/vela.ico"))) };
        var actions = new StackPanel { Spacing = 8, Width = 210, VerticalAlignment = VerticalAlignment.Center };
        Button B(string t, string cmd, bool accent = false)
        {
            var key = Shortcuts.KeyFor(_s.KeyBindings, cmd);
            var b = Ui.Button(t, () => Run(cmd), accent); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Focusable = false; ToolTip.SetTip(b, key);
            var d = new DockPanel(); Avalonia.Automation.AutomationProperties.SetName(b, t); var kt = Ui.Dim(key); kt.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(kt, Dock.Right); d.Children.Add(kt); d.Children.Add(new TextBlock { Text = t }); b.Content = d; b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            return b;
        }
        actions.Children.AddRange([logo, new TextBlock { Text = "Vela", FontSize = 24, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) },
            B(L.T("打开文件", "Open file"), "@open", true), B(L.T("打开文件夹", "Open folder"), "@open-folder"), B(L.T("打开网址", "Open URL"), "@open-url"), B(L.T("播放历史", "History"), "@history")]);
        var recent = _h.All().Where(e => Media.IsUrl(e.Path) || File.Exists(e.Path)).Take(7).ToList();
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 48, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { actions } };
        if (recent.Count > 0)
        {
            var col = new StackPanel { Width = 380, Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = L.T("继续播放", "Continue watching"), Opacity = 0.6, Margin = new Thickness(10, 0, 0, 6) } } };
            foreach (var e in recent)
            {
                var b = Ui.Button("", () => _p.Open([e.Path])); b.Background = Brushes.Transparent; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Focusable = false;
                var when = Ui.Dim(e.Duration > 0 ? $"{Media.Time(e.Position)} / {Media.Time(e.Duration)}" : ""); when.Margin = new Thickness(12, 0, 0, 0); DockPanel.SetDock(when, Dock.Right);
                b.Content = new DockPanel { Children = { when, new TextBlock { Text = e.Title != "" ? e.Title : Media.NameOf(e.Path), TextTrimming = TextTrimming.CharacterEllipsis } } };
                ToolTip.SetTip(b, e.Path); col.Children.Add(b);
            }
            row.Children.Add(col);
        }
        _welcome.Children.Add(new Viewbox { Child = row, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(24, 44, 24, 24) });
    }
}
