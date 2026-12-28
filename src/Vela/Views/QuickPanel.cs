using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Vela.Core;

namespace Vela.Views;

/// <summary>快速设置侧栏：视频 / 音频 / 字幕三页。</summary>
public sealed class QuickPanel : UserControl
{
    readonly PlayerCore _p; readonly Action<string> _action;
    readonly ContentControl _body = new();
    readonly Dictionary<string, RadioButton> _tabs = [];
    public string Tab { get; private set; } = "video";

    public QuickPanel(PlayerCore p, Action<string> action)
    {
        _p = p; _action = action;
        var bar = new UniformTabs();
        foreach (var (k, t) in new[] { ("video", L.T("视频", "Video")), ("audio", L.T("音频", "Audio")), ("subtitle", L.T("字幕", "Subtitles")) })
            _tabs[k] = bar.Add(t, () => Show(k));
        Content = new DockPanel { Children = { bar.With(Dock.Top), new ScrollViewer { Content = _body, Padding = new Thickness(16, 4, 16, 16) } } };
        p.Changed += n => { if (n == "tracks" && IsEffectivelyVisible) Refresh(); };
    }

    public void Show(string tab) { Tab = tab; _tabs[tab].IsChecked = true; Refresh(); }

    public void Refresh() => _body.Content = Tab switch { "audio" => Audio(), "subtitle" => Subtitle(), _ => Video() };

    Control TrackPicker(string kind, string prop, IEnumerable<Track> tracks, Func<Track, bool> selected, bool allowNone = true)
    {
        var items = new List<(string, long?)>();
        if (allowNone) items.Add((L.T("无", "None"), null));
        items.AddRange(tracks.Where(t => t.Type == kind).Select(t => (t.Display, (long?)t.Id)));
        var cur = _p.Tracks.FirstOrDefault(t => t.Type == kind && selected(t))?.Id;
        var c = Ui.Combo(items, cur, id => { if (id != cur) _p.SelectTrack(prop, id); }, double.NaN);
        c.HorizontalAlignment = HorizontalAlignment.Stretch;
        return c;
    }

    double D(string prop, double f = 0) => _p.Mpv.GetDouble(prop, f);
    static string I(double v) => v.ToString("0", CultureInfo.InvariantCulture);
    static string Sec(double v) => v.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "s";
    Control Prop(string label, string prop, double min, double max, double reset, double step, Func<double, string> f) =>
        Ui.SliderRow(label, min, max, D(prop, reset), reset, step, f, v => _p.Mpv.Set(prop, v));

    Control Chips(IEnumerable<(string Label, string Value)> items, string? current, Action<string> set)
    {
        var w = new WrapPanel(); var group = Guid.NewGuid().ToString();
        foreach (var (l, v) in items)
        {
            var b = new RadioButton { Content = l, GroupName = group, IsChecked = v == current, Margin = new Thickness(0, 0, 4, 4), Theme = null };
            UniformTabs.StyleChip(b); b.Click += (_, _) => set(v); w.Children.Add(b);
        }
        return w;
    }

    string? _aspect = "-1", _crop = "";
    string _lastFile = "";

    Control Video()
    {
        if (_lastFile != _p.FilePath) { _lastFile = _p.FilePath; _aspect = "-1"; _crop = _p.Mpv.Get("video-crop") ?? ""; if (_crop == "0x0+0+0") _crop = ""; }
        var s = Ui.V(
            Ui.Header(L.T("视频轨", "Video track")), TrackPicker("video", "vid", _p.Tracks, t => t.Selected),
            Ui.Header(L.T("画面比例", "Aspect ratio")),
            Chips([(L.T("默认", "Default"), "-1"), ("4:3", "4:3"), ("16:9", "16:9"), ("16:10", "16:10"), ("21:9", "21:9"), ("5:4", "5:4")], _aspect, v => { _aspect = v; _p.Mpv.Set("video-aspect-override", v); }),
            Ui.Header(L.T("裁剪", "Crop")),
            Chips([(L.T("无", "None"), ""), .. CropPresets()], _crop, v => { _crop = v; _p.Mpv.Set("video-crop", v); }),
            Ui.Header(L.T("旋转与翻转", "Rotate and flip")),
            Chips([("0°", "0"), ("90°", "90"), ("180°", "180"), ("270°", "270")], I(D("video-rotate")), v => _p.Mpv.Set("video-rotate", v)),
            Ui.Row(L.T("水平镜像", "Flip horizontally"), Ui.Toggle(HasVf("vela_hflip"), v => Flip("hflip", v))),
            Ui.Row(L.T("垂直翻转", "Flip vertically"), Ui.Toggle(HasVf("vela_vflip"), v => Flip("vflip", v))),
            Ui.Header(L.T("播放", "Playback")),
            Ui.SliderRow(L.T("速度", "Speed"), 0.25, 4, _p.Speed, 1, 0.05, v => v.ToString("0.00") + "x", v => _p.Mpv.Set("speed", v)),
            Ui.Row(L.T("反交错", "Deinterlace"), Ui.Toggle(_p.Mpv.Get("deinterlace") == "yes", v => _p.Mpv.Set("deinterlace", v))),
            Ui.Row(L.T("硬件解码", "Hardware decoding"), Ui.Toggle(_p.Mpv.Get("hwdec") != "no", v => _p.Mpv.Set("hwdec", v ? (_p.Settings.HwDec == "no" ? "auto-safe" : _p.Settings.HwDec) : "no")),
                L.T("当前：", "Current: ") + (_p.Mpv.Get("hwdec-current") is { Length: > 0 } h && h != "no" ? h : L.T("软件解码", "software"))),
            Ui.Header(L.T("画面调节", "Picture")),
            Prop(L.T("亮度", "Brightness"), "brightness", -100, 100, 0, 1, I), Prop(L.T("对比度", "Contrast"), "contrast", -100, 100, 0, 1, I),
            Prop(L.T("饱和度", "Saturation"), "saturation", -100, 100, 0, 1, I), Prop(L.T("伽马", "Gamma"), "gamma", -100, 100, 0, 1, I), Prop(L.T("色相", "Hue"), "hue", -100, 100, 0, 1, I),
            Ui.Button(L.T("滤镜…", "Filters…"), () => _action("@filters")));
        return s;
    }

    bool HasVf(string label) => _p.Mpv.Get("vf")?.Contains("@" + label) == true;
    void Flip(string f, bool on) => _p.Mpv.Command("vf", on ? "add" : "remove", on ? $"@vela_{f}:{f}" : $"@vela_{f}");

    IEnumerable<(string, string)> CropPresets()
    {
        double w = D("video-params/w"), h = D("video-params/h");
        if (w <= 0 || h <= 0) yield break;
        foreach (var (n, r) in new[] { ("4:3", 4 / 3.0), ("16:9", 16 / 9.0), ("1.85", 1.85), ("2.35", 2.35), ("1:1", 1) }) yield return (n, Crop((int)w, (int)h, r));
    }

    /// <summary>居中裁剪到指定宽高比，返回 mpv 的 WxH+X+Y。</summary>
    public static string Crop(int w, int h, double ratio)
    {
        int cw = w, ch = h;
        if ((double)w / h > ratio) cw = (int)Math.Round(h * ratio) & ~1; else ch = (int)Math.Round(w / ratio) & ~1;
        return $"{cw}x{ch}+{(w - cw) / 2}+{(h - ch) / 2}";
    }

    Control Audio()
    {
        var devs = Node.Maps(_p.Mpv.GetNode("audio-device-list")).Select(m => (m.Str("description"), m.Str("name"))).ToList();
        var dev = Ui.Combo(devs, _p.Mpv.Get("audio-device") ?? "auto", v => { _p.Settings.AudioDevice = v; _p.Mpv.Set("audio-device", v); }, double.NaN);
        dev.HorizontalAlignment = HorizontalAlignment.Stretch;
        var eq = new StackPanel();
        void BuildEq()
        {
            eq.Children.Clear();
            for (int i = 0; i < 10; i++)
            {
                int n = i, f = PlayerCore.EqBands[i];
                eq.Children.Add(Ui.SliderRow(f >= 1000 ? f / 1000 + " kHz" : f + " Hz", -12, 12, _p.Settings.Equalizer[n], 0, 0.5, v => v.ToString("+0.0;-0.0;0") + " dB", v => { _p.Settings.Equalizer[n] = v; _p.ApplyEqualizer(); }));
            }
        }
        BuildEq();
        var presets = Ui.Combo(EqPresets.Select(p => (p.Name(), p.Gains)), null!, g => { _p.Settings.Equalizer = [.. g]; _p.ApplyEqualizer(); BuildEq(); }, 150);
        presets.PlaceholderText = L.T("预设", "Presets");
        return Ui.V(
            Ui.Header(L.T("音轨", "Audio track")), TrackPicker("audio", "aid", _p.Tracks, t => t.Selected),
            Ui.Button(L.T("加载外部音轨…", "Load audio file…"), () => _action("@load-audio")),
            Ui.Header(L.T("输出设备", "Output device")), dev,
            Ui.Header(L.T("同步", "Sync")), Prop(L.T("音频延迟", "Audio delay"), "audio-delay", -5, 5, 0, 0.1, Sec),
            Ui.Row(L.T("均衡器", "Equalizer"), presets), eq,
            Ui.Button(L.T("滤镜…", "Filters…"), () => _action("@filters")));
    }

    static readonly (Func<string> Name, double[] Gains)[] EqPresets =
    [
        (() => L.T("平直", "Flat"), new double[10]),
        (() => L.T("流行", "Pop"), [-1.5, -1, 0, 2, 4, 4, 2, 0, -1, -1.5]),
        (() => L.T("摇滚", "Rock"), [5, 4, 3, 1, -0.5, -1, 0.5, 2.5, 3.5, 4.5]),
        (() => L.T("古典", "Classical"), [4.5, 3.5, 3, 2.5, -1.5, -1.5, 0, 2, 3, 3.5]),
        (() => L.T("低音增强", "Bass boost"), [6, 5, 4, 2, 0.5, 0, 0, 0, 0, 0]),
        (() => L.T("人声增强", "Vocal"), [-2, -3, -3, 1, 4, 4, 3, 1.5, 0, -1.5]),
    ];

    Control Subtitle()
    {
        long sid2 = long.TryParse(_p.Mpv.Get("secondary-sid"), out var x) ? x : -1;
        var s = _p.Settings;
        return Ui.V(
            Ui.Header(L.T("主字幕", "Subtitle")), TrackPicker("sub", "sid", _p.Tracks, t => t.Selected && t.Id != sid2),
            Ui.Header(L.T("第二字幕", "Secondary subtitle")), TrackPicker("sub", "secondary-sid", _p.Tracks, t => t.Id == sid2),
            Ui.Wrap(Ui.Button(L.T("加载字幕…", "Load file…"), () => _action("@load-subtitle")), Ui.Button(L.T("在线查找…", "Search online…"), () => _action("@find-subtitle"))),
            Ui.Row(L.T("显示字幕", "Show subtitles"), Ui.Toggle(_p.Mpv.Get("sub-visibility") != "no", v => _p.Mpv.Set("sub-visibility", v))),
            Ui.Header(L.T("同步与位置", "Sync and position")),
            Prop(L.T("字幕延迟", "Subtitle delay"), "sub-delay", -10, 10, 0, 0.1, Sec),
            Prop(L.T("缩放", "Scale"), "sub-scale", 0.3, 3, 1, 0.05, v => v.ToString("0.00") + "x"),
            Prop(L.T("垂直位置", "Vertical position"), "sub-pos", 0, 110, 100, 1, I),
            Ui.Header(L.T("文字样式", "Text style")),
            Ui.SliderRow(L.T("字号", "Font size"), 16, 100, s.SubFontSize, 42, 1, I, v => { s.SubFontSize = v; _p.Mpv.Set("sub-font-size", v); }),
            Ui.SliderRow(L.T("描边", "Outline"), 0, 8, s.SubBorderSize, 2.5, 0.5, v => v.ToString("0.0"), v => { s.SubBorderSize = v; _p.Mpv.Set("sub-border-size", v); }),
            Ui.Row(L.T("文字颜色", "Text color"), Chips([(L.T("白", "White"), "#FFFFFF"), (L.T("黄", "Yellow"), "#FFE066"), (L.T("青", "Cyan"), "#7FE7F0"), (L.T("绿", "Green"), "#9BE58B")], s.SubColor, v => { s.SubColor = v; _p.Mpv.Set("sub-color", v); })),
            Ui.Row(L.T("覆盖 ASS 样式", "Override ASS styles"), Ui.Toggle(_p.Mpv.Get("sub-ass-override") == "force", v => _p.Mpv.Set("sub-ass-override", v ? "force" : "scale"))));
    }
}

/// <summary>等宽分段标签。</summary>
public sealed class UniformTabs : Border
{
    readonly Avalonia.Controls.Primitives.UniformGrid _g = new() { Rows = 1 };
    readonly string _group = Guid.NewGuid().ToString();
    public UniformTabs() { Child = _g; BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Gray, 0.25); BorderThickness = new Thickness(0, 0, 0, 1); }
    public UniformTabs With(Dock d) { DockPanel.SetDock(this, d); return this; }

    public RadioButton Add(string text, Action click)
    {
        var b = new RadioButton { Content = text, GroupName = _group, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        StyleTab(b); b.Click += (_, _) => click(); _g.Children.Add(b);
        return b;
    }

    /// <summary>文字标签，选中时下方有蓝线。</summary>
    static void StyleTab(RadioButton b)
    {
        b.Focusable = false; b.MinWidth = 0; b.MinHeight = 0;
        b.Template = new Avalonia.Controls.Templates.FuncControlTemplate<RadioButton>((r, _) =>
        {
            var t = new TextBlock { Text = r.Content?.ToString(), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
            var bd = new Border { Background = Avalonia.Media.Brushes.Transparent, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(6, 11, 6, 9), Child = t };
            void Paint() { bool on = r.IsChecked == true; bd.BorderBrush = on ? Ui.Accent : Avalonia.Media.Brushes.Transparent; t.Opacity = on ? 1 : r.IsPointerOver ? 0.85 : 0.6; t.FontWeight = on ? Avalonia.Media.FontWeight.SemiBold : Avalonia.Media.FontWeight.Normal; }
            r.PropertyChanged += (_, e) => { if (e.Property == Avalonia.Controls.Primitives.ToggleButton.IsCheckedProperty || e.Property == InputElement_IsPointerOver) Paint(); };
            Paint(); return bd;
        });
    }

    /// <summary>把单选按钮改成小方块外观。</summary>
    public static void StyleChip(RadioButton b)
    {
        b.Focusable = false; b.MinWidth = 0; b.MinHeight = 0;
        b.Template = new Avalonia.Controls.Templates.FuncControlTemplate<RadioButton>((r, _) =>
        {
            var bd = new Border { CornerRadius = new CornerRadius(2), Padding = new Thickness(10, 5), Child = new TextBlock { Text = r.Content?.ToString(), FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center } };
            void Paint() => bd.Background = r.IsChecked == true ? Ui.Accent : new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Gray, r.IsPointerOver ? 0.35 : 0.2);
            r.PropertyChanged += (_, e) => { if (e.Property == Avalonia.Controls.Primitives.ToggleButton.IsCheckedProperty || e.Property == InputElement_IsPointerOver) Paint(); };
            Paint(); return bd;
        });
    }
    static readonly AvaloniaProperty InputElement_IsPointerOver = Avalonia.Input.InputElement.IsPointerOverProperty;
}
