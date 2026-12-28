using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Vela.Core;

namespace Vela.Views;

/// <summary>对话框基类：Esc 关闭。</summary>
public abstract class Dialog : Window
{
    protected Dialog(string title, double w, double h, bool resize = true)
    {
        Title = title; Width = w; Height = h; CanResize = resize; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        KeyDown += (_, e) => { if (e.Key == Key.Escape && !e.Handled) Close(); };
    }
}

public sealed class OpenUrlDialog : Dialog
{
    public OpenUrlDialog(Action<string> open) : base(L.T("打开网址", "Open URL"), 520, 190, false)
    {
        var box = new TextBox { PlaceholderText = "https://" }; var err = Ui.Dim(L.T("支持直链、HLS/DASH、RTSP 等；视频网站需要安装 yt-dlp。", "Direct links, HLS/DASH, RTSP and more. Video sites need yt-dlp."));
        void Go()
        {
            var t = box.Text?.Trim() ?? "";
            if (t != "" && !t.Contains("://")) t = "https://" + t;
            if (!Uri.TryCreate(t, UriKind.Absolute, out _)) { err.Text = L.T("这不是有效的网址", "That is not a valid URL"); return; }
            Close(); open(t);
        }
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Go(); } };
        var b = Ui.H(Ui.Button(L.T("取消", "Cancel"), Close), Ui.Button(L.T("播放", "Play"), Go, true)); b.HorizontalAlignment = HorizontalAlignment.Right;
        var p = Ui.V(box, err, b); p.Margin = new Thickness(20); p.Spacing = 12; Content = p;
        Opened += (_, _) => box.Focus();
    }
}

public sealed class GotoDialog : Dialog
{
    public GotoDialog(Action<double> go) : base(L.T("跳转到时间", "Jump to time"), 340, 170, false)
    {
        var box = new TextBox { PlaceholderText = "1:23:45  /  90  /  50%" }; var err = Ui.Dim("");
        void Go() { if (Media.ParseTime(box.Text ?? "") is { } t) { Close(); go(t); } else err.Text = L.T("格式示例：1:23:45、90、50%", "Examples: 1:23:45, 90, 50%"); }
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Go(); } };
        var b = Ui.Button(L.T("跳转", "Go"), Go, true); b.HorizontalAlignment = HorizontalAlignment.Right;
        var p = Ui.V(box, err, b); p.Margin = new Thickness(20); Content = p;
        Opened += (_, _) => box.Focus();
    }
}

public sealed class AboutDialog : Dialog
{
    public AboutDialog() : base(L.T("关于 Vela", "About Vela"), 440, 300, false)
    {
        var p = Ui.V(new TextBlock { Text = "Vela Player " + typeof(App).Assembly.GetName().Version?.ToString(3), FontSize = 20, FontWeight = FontWeight.SemiBold },
            new TextBlock { TextWrapping = TextWrapping.Wrap, Text = L.T("以 mpv 为播放内核、参考 IINA 设计的 Windows 播放器。", "A Windows media player built on mpv, inspired by IINA.") },
            Ui.Dim(L.T("以 GPL-3.0 发布。使用了 libmpv (GPL)、FFmpeg、Avalonia (MIT)、Material Icons (Apache-2.0)。随附的 libmpv 为 GPL 构建，再分发时需遵守 GPL。", "Released under GPL-3.0. Uses libmpv (GPL), FFmpeg, Avalonia (MIT) and Material Icons (Apache-2.0). The bundled libmpv is a GPL build; redistribution must follow the GPL.")),
            Ui.Dim(L.T("数据目录：", "Data folder: ") + AppPaths.Root), Ui.Button(L.T("打开数据目录", "Open data folder"), () => Platform.Shell.Reveal(AppPaths.Root)));
        p.Margin = new Thickness(24); p.Spacing = 10; Content = p;
    }
}

public sealed class LogWindow : Dialog
{
    public LogWindow(PlayerCore p) : base(L.T("日志", "Log"), 760, 460)
    {
        var t = new TextBox { IsReadOnly = true, AcceptsReturn = true, FontFamily = new("Consolas,Menlo,monospace"), FontSize = 12, Text = p.LogText(), Margin = new Thickness(10) };
        var b = Ui.Button(L.T("刷新", "Refresh"), () => t.Text = p.LogText()); b.Margin = new Thickness(10, 0, 10, 10); DockPanel.SetDock(b, Dock.Bottom);
        Content = new DockPanel { Children = { b, t } };
    }
}

public sealed class HistoryWindow : Dialog
{
    public HistoryWindow(History h, Action<List<string>> open) : base(L.T("播放历史", "History"), 760, 520)
    {
        var list = new ListBox { SelectionMode = SelectionMode.Multiple, Margin = new Thickness(10, 0) }; list.Classes.Add("flat");
        list.ItemTemplate = new FuncDataTemplate<HistoryEntry>((e, _) =>
        {
            if (e == null) return null;
            var info = Ui.Dim((e.Duration > 0 ? $"{Media.Time(e.Position)} / {Media.Time(e.Duration)}    " : "") + e.LastPlayed.ToString("g")); info.VerticalAlignment = VerticalAlignment.Center; info.Margin = new Thickness(16, 0, 0, 0); DockPanel.SetDock(info, Dock.Right);
            var path = Ui.Dim(e.Path); path.TextWrapping = TextWrapping.NoWrap; path.TextTrimming = TextTrimming.CharacterEllipsis; path.FontSize = 11;
            return new DockPanel { Children = { info, new StackPanel { Children = { new TextBlock { Text = e.Title != "" ? e.Title : Media.NameOf(e.Path), TextTrimming = TextTrimming.CharacterEllipsis }, path } } } };
        });
        var search = new TextBox { PlaceholderText = L.T("搜索历史", "Search history") };
        void Load() { var q = search.Text ?? ""; list.ItemsSource = h.All().Where(e => q == "" || e.Title.Contains(q, StringComparison.CurrentCultureIgnoreCase) || e.Path.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList(); }
        List<string> Sel() => list.SelectedItems?.OfType<HistoryEntry>().Select(e => e.Path).ToList() ?? [];
        search.TextChanged += (_, _) => Load(); list.DoubleTapped += (_, _) => { if (Sel() is { Count: > 0 } s) open(s); };
        list.KeyDown += (_, e) => { if (e.Key == Key.Delete) h.Remove(Sel()); else if (e.Key == Key.Enter && Sel() is { Count: > 0 } s) open(s); };
        Action changed = () => Dispatcher.UIThread.Post(Load); h.Changed += changed; Closed += (_, _) => h.Changed -= changed;
        // 清空需要二次点击确认
        Button clear = null!; clear = Ui.Button(L.T("清空历史", "Clear history"), () => { if (clear.Tag == null) { clear.Tag = 1; clear.Content = L.T("再次点击确认清空", "Click again to confirm"); } else { h.Clear(); clear.Tag = null; clear.Content = L.T("清空历史", "Clear history"); } });
        var bar = Ui.H(Ui.Button(L.T("播放", "Play"), () => { if (Sel() is { Count: > 0 } s) open(s); }, true), Ui.Button(L.T("删除所选", "Remove selected"), () => h.Remove(Sel())), clear);
        bar.Margin = new Thickness(10); DockPanel.SetDock(bar, Dock.Bottom); search.Margin = new Thickness(10); DockPanel.SetDock(search, Dock.Top);
        Content = new DockPanel { Children = { search, bar, list } }; Load();
    }
}

public sealed class InspectorWindow : Dialog
{
    public InspectorWindow(PlayerCore p) : base(L.T("媒体信息", "Media inspector"), 520, 640)
    {
        var body = new StackPanel { Margin = new Thickness(18, 4, 18, 18) }; Content = new ScrollViewer { Content = body };
        (string, string, string)[][] groups =
        [
            [("", L.T("文件", "File"), ""), ("path", L.T("路径", "Path"), ""), ("file-format", L.T("格式", "Format"), ""), ("file-size", L.T("大小", "Size"), "size"), ("duration", L.T("时长", "Duration"), "time"), ("chapters", L.T("章节数", "Chapters"), ""), ("editions", L.T("版本数", "Editions"), "")],
            [("", L.T("视频", "Video"), ""), ("video-codec", L.T("编码", "Codec"), ""), ("video-params/w", L.T("宽", "Width"), ""), ("video-params/h", L.T("高", "Height"), ""), ("container-fps", L.T("帧率", "Frame rate"), ""), ("estimated-vf-fps", L.T("实际帧率", "Measured rate"), ""), ("video-bitrate", L.T("码率", "Bitrate"), "bps"), ("video-params/pixelformat", L.T("像素格式", "Pixel format"), ""), ("video-params/primaries", L.T("色域", "Primaries"), ""), ("video-params/gamma", L.T("传递函数", "Transfer"), ""), ("hwdec-current", L.T("硬件解码", "Hardware decoding"), ""), ("frame-drop-count", L.T("输出丢帧", "Dropped by output"), ""), ("decoder-frame-drop-count", L.T("解码丢帧", "Dropped by decoder"), "")],
            [("", L.T("音频", "Audio"), ""), ("audio-codec", L.T("编码", "Codec"), ""), ("audio-params/samplerate", L.T("采样率", "Sample rate"), ""), ("audio-params/hr-channels", L.T("声道", "Channels"), ""), ("audio-params/format", L.T("采样格式", "Sample format"), ""), ("audio-bitrate", L.T("码率", "Bitrate"), "bps"), ("current-ao", L.T("输出", "Output"), ""), ("avsync", L.T("音画差", "A/V sync"), "")],
            [("", L.T("缓存", "Cache"), ""), ("demuxer-cache-duration", L.T("已缓存秒数", "Buffered seconds"), ""), ("cache-speed", L.T("下载速度", "Download speed"), "Bps")],
        ];
        var live = new List<(string, string, TextBlock)>();
        foreach (var g in groups)
        {
            body.Children.Add(Ui.Header(g[0].Item2));
            foreach (var (prop, label, kind) in g.Skip(1))
            {
                var v = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap }; var l = Ui.Dim(label); l.Width = 130;
                DockPanel.SetDock(l, Dock.Left); body.Children.Add(new DockPanel { Margin = new Thickness(0, 2), Children = { l, v } }); live.Add((prop, kind, v));
            }
        }
        void Load()
        {
            foreach (var (prop, kind, t) in live)
            {
                var s = p.Mpv.Get(prop); double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d);
                var x = string.IsNullOrEmpty(s) ? "—" : kind switch { "size" => $"{d / 1048576:0.0} MB", "time" => Media.Time(d, true), "bps" => $"{d / 1000:0} kbps", "Bps" => $"{d / 1024:0} KB/s", _ => s };
                if (t.Text != x) t.Text = x;
            }
        }
        var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; tm.Tick += (_, _) => Load(); tm.Start(); Closed += (_, _) => tm.Stop(); Load();
    }
}

public sealed class FilterWindow : Dialog
{
    static (string, string, bool)[] Presets =>
    [
        (L.T("锐化", "Sharpen"), "lavfi=[unsharp=5:5:0.8]", false), (L.T("降噪", "Denoise"), "lavfi=[hqdn3d]", false), (L.T("黑白", "Grayscale"), "lavfi=[hue=s=0]", false), (L.T("去色带", "Deband"), "lavfi=[deband]", false),
        (L.T("夜间模式（压缩动态范围）", "Night mode (compress range)"), "lavfi=[dynaudnorm=f=250:g=15]", true), (L.T("响度标准化", "Loudness normalization"), "lavfi=[loudnorm]", true), (L.T("加宽立体声", "Stereo widening"), "lavfi=[extrastereo]", true), (L.T("耳机串扰", "Headphone crossfeed"), "lavfi=[crossfeed]", true),
    ];
    readonly PlayerCore _p; readonly StackPanel _list = new() { Spacing = 4 }; readonly TextBlock _err = Ui.Dim("");

    public FilterWindow(PlayerCore p) : base(L.T("滤镜", "Filters"), 620, 500)
    {
        _p = p;
        var name = new TextBox { PlaceholderText = L.T("名称", "Name"), Width = 130 }; var text = new TextBox { PlaceholderText = "lavfi=[eq=contrast=1.2]" };
        var kind = Ui.Combo([(L.T("视频", "Video"), false), (L.T("音频", "Audio"), true)], false, _ => { }, 90);
        var preset = Ui.Combo(Presets.Select(x => (x.Item1, x)), default, x => { name.Text = x.Item1; text.Text = x.Item2; kind.SelectedIndex = x.Item3 ? 1 : 0; }, 220); preset.PlaceholderText = L.T("从预设选择", "Choose a preset");
        var add = Ui.Button(L.T("添加并启用", "Add and enable"), () =>
        {
            var f = new SavedFilter { Name = string.IsNullOrWhiteSpace(name.Text) ? text.Text ?? "" : name.Text, Filter = text.Text?.Trim() ?? "", IsAudio = kind.SelectedIndex == 1 };
            if (f.Filter == "") return;
            if (Enable(f, true)) { p.Settings.Filters.Add(f); p.Settings.Save(); Load(); }
        }, true);
        DockPanel.SetDock(name, Dock.Left); DockPanel.SetDock(kind, Dock.Left); name.Margin = kind.Margin = new Thickness(0, 0, 6, 0);
        var form = Ui.V(Ui.Header(L.T("新建滤镜", "New filter")), preset, new DockPanel { Children = { name, kind, text } }, _err, add);
        var intro = Ui.Dim(L.T("使用 mpv 滤镜语法，lavfi=[…] 内可写任意 FFmpeg 滤镜。", "Uses mpv filter syntax; any FFmpeg filter works inside lavfi=[…]."));
        var all = Ui.V(intro, _list, form); all.Margin = new Thickness(20); Content = new ScrollViewer { Content = all }; Load();
    }

    static string Label(SavedFilter f) => "@vela_f" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(f.Filter)))[..8].ToLowerInvariant();
    bool Enable(SavedFilter f, bool on)
    {
        var e = _p.Mpv.CommandSync(f.IsAudio ? "af" : "vf", on ? "add" : "remove", on ? Label(f) + ":" + f.Filter : Label(f));
        _err.Text = on && e != null ? L.T("滤镜无法启用，请检查语法：", "Could not enable the filter; check its syntax: ") + e : "";
        return e == null;
    }
    void Load()
    {
        _list.Children.Clear();
        foreach (var f in _p.Settings.Filters)
        {
            bool on = _p.Mpv.Get(f.IsAudio ? "af" : "vf")?.Contains(Label(f)) == true;
            var t = Ui.Toggle(on, v => { if (!Enable(f, v) && v) Dispatcher.UIThread.Post(Load); });
            var del = Ui.Button(L.T("删除", "Delete"), () => { Enable(f, false); _p.Settings.Filters.Remove(f); _p.Settings.Save(); Load(); });
            _list.Children.Add(Ui.Row(f.Name, Ui.H(t, del), (f.IsAudio ? L.T("音频  ", "Audio  ") : L.T("视频  ", "Video  ")) + f.Filter));
        }
    }
}

public sealed class SubtitleSearchWindow : Dialog
{
    public SubtitleSearchWindow(PlayerCore p) : base(L.T("在线查找字幕", "Search subtitles online"), 700, 480)
    {
        var http = OnlineSubtitles.CreateClient(p.Settings); var svc = new OnlineSubtitles(p.Settings, http); Closed += (_, _) => http.Dispose();
        var file = p.FilePath; var q = new TextBox { Text = file == "" ? "" : System.IO.Path.GetFileNameWithoutExtension(Media.NameOf(file)) };
        var langs = new TextBox { Text = L.SubtitleSearchLangs, Width = 130 };
        var status = Ui.Dim(svc.Configured ? L.T("搜索会把关键词和文件哈希发送给字幕网站。", "Searching sends the keywords and file hash to the subtitle sites.") : L.T("需要先在“设置 → 字幕”里填写 OpenSubtitles API Key 或射手网(伪) Token。", "First add an OpenSubtitles API key or assrt token in Settings → Subtitles."));
        var list = new ListBox(); list.Classes.Add("flat");
        list.ItemTemplate = new FuncDataTemplate<SubtitleResult>((r, _) => r == null ? null : Ui.V(new TextBlock { Text = r.Name, TextWrapping = TextWrapping.Wrap }, Ui.Dim($"{r.Source}  ·  {r.Lang}  ·  {r.Info}")));
        Button go = null!, dl = null!;
        async Task Search()
        {
            if (string.IsNullOrWhiteSpace(q.Text)) return;
            go.IsEnabled = false; status.Text = L.T("正在搜索…", "Searching…");
            try
            {
                string? hash = null;
                if (File.Exists(file)) try { hash = await Task.Run(() => OnlineSubtitles.Hash(file)); } catch (IOException) { }
                var (res, err) = await svc.Search(q.Text, hash, langs.Text ?? "");
                list.ItemsSource = res; status.Text = L.F("找到 {0} 条", "{0} result(s)", res.Count) + (err.Count > 0 ? "  ·  " + string.Join("; ", err) : "");
            }
            finally { go.IsEnabled = svc.Configured; }
        }
        async Task Download()
        {
            if (list.SelectedItem is not SubtitleResult r) return;
            dl.IsEnabled = false; status.Text = L.T("正在下载…", "Downloading…");
            try { p.LoadSubtitle(await svc.Download(r)); status.Text = L.T("字幕已加载", "Subtitle loaded"); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or System.Text.Json.JsonException) { status.Text = L.T("下载失败：", "Download failed: ") + e.Message; }
            finally { dl.IsEnabled = true; }
        }
        go = Ui.Button(L.T("搜索", "Search"), () => Ui.Fire(Search()), true); go.IsEnabled = svc.Configured; dl = Ui.Button(L.T("下载并加载", "Download and load"), () => Ui.Fire(Download()));
        q.KeyDown += (_, e) => { if (e.Key == Key.Enter && svc.Configured) Ui.Fire(Search()); }; list.DoubleTapped += (_, _) => Ui.Fire(Download());
        DockPanel.SetDock(go, Dock.Right); DockPanel.SetDock(langs, Dock.Right); go.Margin = langs.Margin = new Thickness(6, 0, 0, 0);
        var top = new DockPanel { Children = { go, langs, q } }; DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(status, Dock.Top); DockPanel.SetDock(dl, Dock.Bottom); status.Margin = new Thickness(0, 8); dl.Margin = new Thickness(0, 8, 0, 0);
        Content = new DockPanel { Margin = new Thickness(16), Children = { top, status, dl, list } };
    }
}
