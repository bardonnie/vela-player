using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Vela.Core;
using Vela.Platform;

namespace Vela.Views;

public sealed class SettingsWindow : Dialog
{
    readonly PlayerCore _p; readonly Settings _s; readonly Action _ui;
    readonly ScrollViewer _page = new();

    public SettingsWindow(PlayerCore p, Action applyUi) : base(L.T("设置", "Settings"), 780, 580)
    {
        _p = p; _s = p.Settings; _ui = applyUi;
        var pages = new (string, Func<Control>)[]
        {
            (L.T("通用", "General"), General), (L.T("界面", "Interface"), Interface), (L.T("视频和音频", "Video and audio"), Av), (L.T("字幕", "Subtitles"), Subs),
            (L.T("网络", "Network"), Network), (L.T("控制", "Controls"), Controls), (L.T("快捷键", "Key bindings"), Keys), (L.T("高级", "Advanced"), Advanced),
        };
        var nav = new ListBox { Width = 160, ItemsSource = pages.Select(x => x.Item1).ToList(), Margin = new Thickness(8) }; nav.Classes.Add("flat");
        nav.SelectionChanged += (_, _) => { if (nav.SelectedIndex >= 0) { _page.Content = new Border { Padding = new Thickness(20, 8, 24, 24), Child = pages[nav.SelectedIndex].Item2() }; _page.Offset = default; } };
        DockPanel.SetDock(nav, Dock.Left); Content = new DockPanel { Children = { nav, _page } }; nav.SelectedIndex = 0;
        // 文本框靠失焦提交，关窗时确保最后一次编辑也生效
        Closing += (_, _) => { nav.Focus(); Save(); };
    }

    void Save() { _p.ApplySettings(); _ui(); }
    Control T(string label, bool v, Action<bool> set, string? hint = null) => Ui.Row(label, Ui.Toggle(v, x => { set(x); Save(); }), hint);
    Control C<TV>(string label, IEnumerable<(string, TV)> items, TV cur, Action<TV> set, string? hint = null) => Ui.Row(label, Ui.Combo(items, cur, x => { set(x); Save(); }), hint);
    Control X(string label, string v, Action<string> set, string ph = "", string? hint = null, bool secret = false)
    {
        var t = Ui.Text(v, x => { set(x.Trim()); Save(); }, ph); if (secret) t.PasswordChar = '•'; return Ui.Row(label, t, hint);
    }
    Control N(string label, double v, double min, double max, double step, Action<double> set, string? hint = null)
    {
        var n = new NumericUpDown { Value = (decimal)v, Minimum = (decimal)min, Maximum = (decimal)max, Increment = (decimal)step, Width = 140 };
        n.ValueChanged += (_, e) => { if (e.NewValue is { } x) { set((double)x); Save(); } }; return Ui.Row(label, n, hint);
    }

    Control General() => Ui.V(
        C(L.T("语言", "Language"), [(L.T("跟随系统", "System"), "auto"), ("简体中文", "zh"), ("English", "en")], _s.Language, v => _s.Language = v, L.T("重启后生效", "Takes effect after restart")),
        C(L.T("对话框主题", "Dialog theme"), [(L.T("深色", "Dark"), "dark"), (L.T("浅色", "Light"), "light"), (L.T("跟随系统", "System"), "system")], _s.Theme, v => _s.Theme = v),
        Ui.Header(L.T("播放", "Playback")),
        T(L.T("从上次位置继续播放", "Resume from last position"), _s.ResumePlayback, v => _s.ResumePlayback = v),
        T(L.T("记录播放历史", "Keep playback history"), _s.KeepHistory, v => _s.KeepHistory = v, L.T("关闭后也不再记录续播位置", "Turning this off also stops saving positions")),
        T(L.T("自动把同文件夹的媒体加入列表", "Add other media in the folder"), _s.AutoLoadSiblings, v => _s.AutoLoadSiblings = v),
        T(L.T("最小化时暂停", "Pause when minimized"), _s.PauseOnMinimize, v => _s.PauseOnMinimize = v),
        T(L.T("只运行一个窗口", "Use a single window"), _s.SingleInstance, v => _s.SingleInstance = v, L.T("重启后生效", "Takes effect after restart")),
        Ui.Header(L.T("更新", "Updates")),
        T(L.T("自动检查更新", "Check for updates automatically"), _s.CheckUpdates, v => _s.CheckUpdates = v, L.T("每天访问一次 GitHub，发现新版本时提示，不会自行安装", "Contacts GitHub once a day and tells you about new versions. Never installs by itself.")),
        Ui.Header(L.T("截图", "Screenshots")),
        X(L.T("保存位置", "Folder"), _s.ScreenshotDir, v => _s.ScreenshotDir = v, PlayerCore.ScreenshotDir(new Settings())),
        C(L.T("格式", "Format"), [("PNG", "png"), ("JPEG", "jpg"), ("WebP", "webp")], _s.ScreenshotFormat, v => _s.ScreenshotFormat = v),
        T(L.T("包含字幕", "Include subtitles"), _s.ScreenshotSubs, v => _s.ScreenshotSubs = v),
        Ui.Header(L.T("默认播放器", "Default player")),
        Ui.Dim(OperatingSystem.IsWindows() ? L.T("Windows 要求由你本人确认：在打开的“默认应用”页面点“设为默认值”，或为各格式选择 Vela。", "Windows needs you to confirm: on the Default apps page, choose Set default or pick Vela for each format.") : L.T("仅 Windows 可用", "Windows only")),
        Ui.H(Win(L.T("设为默认播放器…", "Set as default player…"), () => { if (OperatingSystem.IsWindows()) { Shell.RegisterFileTypes(); Shell.OpenDefaultApps(); } }), Win(L.T("取消文件关联", "Remove file associations"), () => { if (OperatingSystem.IsWindows()) Shell.UnregisterFileTypes(); })));

    static Button Win(string t, Action a) { var b = Ui.Button(t, a); b.IsEnabled = OperatingSystem.IsWindows(); return b; }

    Control Interface() => Ui.V(
        C(L.T("控制条样式", "Controller style"), [(L.T("悬浮", "Floating"), "floating"), (L.T("底部", "Bottom"), "bottom")], _s.OscStyle, v => _s.OscStyle = v),
        N(L.T("自动隐藏延迟（秒）", "Hide after (seconds)"), _s.OscHideDelay, 0.5, 20, 0.5, v => _s.OscHideDelay = v),
        T(L.T("显示剩余时间", "Show remaining time"), _s.ShowRemaining, v => _s.ShowRemaining = v),
        T(L.T("进度条缩略图预览", "Thumbnail preview on the seek bar"), _s.ShowThumbnails, v => _s.ShowThumbnails = v),
        T(L.T("打开视频时调整窗口大小", "Resize the window to fit the video"), _s.ResizeToVideo, v => _s.ResizeToVideo = v),
        T(L.T("播放音频时自动进入音乐模式", "Switch to music mode for audio files"), _s.AutoMusicMode, v => _s.AutoMusicMode = v));

    Control Av() => Ui.V(
        C(L.T("硬件解码", "Hardware decoding"), [(L.T("自动（推荐）", "Auto (recommended)"), "auto-safe"), (L.T("自动（回拷）", "Auto (copy back)"), "auto-copy-safe"), (L.T("关闭", "Off"), "no")], _s.HwDec, v => _s.HwDec = v),
        N(L.T("最大音量（%）", "Maximum volume (%)"), _s.MaxVolume, 100, 300, 10, v => _s.MaxVolume = v),
        X(L.T("首选音轨语言", "Preferred audio languages"), _s.AudioLang, v => _s.AudioLang = v, "zh,ja,en", L.T("用逗号分隔的语言代码", "Comma-separated language codes")));

    Control Subs() => Ui.V(
        X(L.T("首选字幕语言", "Preferred subtitle languages"), _s.SubLang, v => _s.SubLang = v, "zh,chi,en"),
        X(L.T("字体", "Font"), _s.SubFont, v => _s.SubFont = v, "Microsoft YaHei", L.T("留空使用系统默认", "Leave empty for the system default")),
        N(L.T("字号", "Font size"), _s.SubFontSize, 10, 150, 1, v => _s.SubFontSize = v),
        X(L.T("文字颜色", "Text color"), _s.SubColor, v => _s.SubColor = v, "#FFFFFF"), X(L.T("描边颜色", "Outline color"), _s.SubBorderColor, v => _s.SubBorderColor = v, "#000000"),
        N(L.T("描边宽度", "Outline width"), _s.SubBorderSize, 0, 10, 0.5, v => _s.SubBorderSize = v), T(L.T("粗体", "Bold"), _s.SubBold, v => _s.SubBold = v),
        C(L.T("文本编码", "Text encoding"), [(L.T("自动检测", "Detect"), "auto"), ("UTF-8", "utf-8"), ("GB18030", "gb18030"), ("Big5", "big5"), ("Shift-JIS", "shift-jis"), ("EUC-KR", "euc-kr"), ("Windows-1252", "cp1252")], _s.SubEncoding, v => _s.SubEncoding = v),
        Ui.Header(L.T("在线字幕", "Online subtitles")),
        X("OpenSubtitles API Key", _s.OpenSubtitlesKey, v => _s.OpenSubtitlesKey = v, "", L.T("在 opensubtitles.com 的 API consumers 页面申请", "Create one under API consumers on opensubtitles.com"), true),
        X(L.T("射手网(伪) Token", "assrt.net token"), _s.AssrtToken, v => _s.AssrtToken = v, "", L.T("在 assrt.net 用户面板获取", "From your assrt.net account page"), true),
        Ui.Dim(L.T("密钥以明文保存在本机设置文件中。", "Keys are stored as plain text in the local settings file.")));

    Control Network() => Ui.V(
        X(L.T("HTTP 代理", "HTTP proxy"), _s.Proxy, v => _s.Proxy = v, "http://127.0.0.1:7890"), X("User-Agent", _s.UserAgent, v => _s.UserAgent = v),
        N(L.T("缓存时长（秒）", "Cache (seconds)"), _s.CacheSeconds, 1, 3600, 10, v => _s.CacheSeconds = v),
        X(L.T("yt-dlp 路径", "yt-dlp path"), _s.YtdlPath, v => _s.YtdlPath = v, "yt-dlp.exe", L.T("用于播放视频网站；留空则在 PATH 和程序目录中查找。重启后生效", "For video sites; leave empty to search PATH and the app folder. Restart to apply")),
        X(L.T("yt-dlp 清晰度", "yt-dlp format"), _s.YtdlFormat, v => _s.YtdlFormat = v, "bestvideo[height<=1080]+bestaudio/best"));

    Control Controls() => Ui.V(
        C(L.T("单击画面", "Single click"), [(L.T("播放/暂停", "Play/pause"), "pause"), (L.T("显示/隐藏控制条", "Show/hide controller"), "osc"), (L.T("无动作", "Nothing"), "none")], _s.ClickAction, v => _s.ClickAction = v),
        C(L.T("垂直滚轮", "Vertical wheel"), [(L.T("音量", "Volume"), "volume"), (L.T("进度", "Seek"), "seek"), (L.T("无动作", "Nothing"), "none")], _s.WheelAction, v => _s.WheelAction = v),
        N(L.T("滚轮跳转步长（秒）", "Wheel seek step (seconds)"), _s.SeekStep, 1, 60, 1, v => _s.SeekStep = v),
        Ui.Dim(L.T("双击或中键切换全屏，右键打开菜单，水平滚动调整进度，按住画面可拖动窗口。", "Double-click or middle-click toggles full screen, right-click opens the menu, horizontal scroll seeks, and dragging the picture moves the window.")));

    Control Keys()
    {
        var rows = new StackPanel { Spacing = 3 };
        void Load()
        {
            rows.Children.Clear();
            var dup = _s.KeyBindings.GroupBy(b => Shortcuts.Normalize(b.Key)).Where(g => g.Key != "" && g.Count() > 1).Select(g => g.Key).ToHashSet();
            foreach (var b in _s.KeyBindings)
            {
                var key = new TextBox { Text = b.Key, IsReadOnly = true, Width = 170, PlaceholderText = L.T("按下按键", "Press keys") };
                if (dup.Contains(Shortcuts.Normalize(b.Key))) { key.BorderBrush = Brushes.OrangeRed; ToolTip.SetTip(key, L.T("与其他快捷键重复，后面的生效", "Duplicate; the later one wins")); }
                key.AddHandler(KeyDownEvent, (_, e) =>
                {
                    e.Handled = true;
                    if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin or Key.Tab) return;
                    b.Key = MainWindow.KeyName(e.Key, e.KeyModifiers); key.Text = b.Key; _s.Save();
                }, RoutingStrategies.Tunnel);
                var cmd = new TextBox { Text = b.Command, PlaceholderText = "@fullscreen / seek 10" }; cmd.LostFocus += (_, _) => { b.Command = cmd.Text?.Trim() ?? ""; _s.Save(); };
                var del = Ui.Button("✕", () => { _s.KeyBindings.Remove(b); _s.Save(); Load(); }); DockPanel.SetDock(key, Dock.Left); DockPanel.SetDock(del, Dock.Right); key.Margin = new Thickness(0, 0, 6, 0); del.Margin = new Thickness(6, 0, 0, 0);
                rows.Children.Add(new DockPanel { Children = { key, del, cmd } });
            }
        }
        Load();
        return Ui.V(Ui.Dim(L.T("点左侧输入框后按下新的按键即可修改。命令可以是 @ 开头的播放器动作，或任意 mpv 命令。", "Click a key box and press the new shortcut. Commands are player actions starting with @, or any mpv command.")),
            Ui.H(Ui.Button(L.T("添加", "Add"), () => { _s.KeyBindings.Insert(0, new Shortcut()); Load(); }), Ui.Button(L.T("恢复默认", "Restore defaults"), () => { _s.KeyBindings = Shortcuts.Defaults(); _s.Save(); Load(); })), rows);
    }

    Control Advanced()
    {
        var extra = new TextBox { Text = _s.ExtraOptions, AcceptsReturn = true, Height = 130, FontFamily = new("Consolas,Menlo,monospace"), PlaceholderText = "scale=ewa_lanczossharp\ndeband=yes" };
        extra.LostFocus += (_, _) => { _s.ExtraOptions = extra.Text ?? ""; _s.Save(); };
        return Ui.V(T(L.T("使用 mpv 配置目录", "Use the mpv config folder"), _s.UseMpvConfig, v => _s.UseMpvConfig = v, L.T("读取 mpv.conf，并加载 scripts 里的 Lua/JS 脚本。重启后生效", "Reads mpv.conf and loads Lua/JS scripts. Restart to apply")),
            Ui.Button(L.T("打开 mpv 配置目录", "Open mpv config folder"), () => Shell.Reveal(AppPaths.Mpv)),
            Ui.Header(L.T("附加 mpv 选项（每行一个，重启后生效）", "Extra mpv options (one per line, restart to apply)")), extra);
    }
}
