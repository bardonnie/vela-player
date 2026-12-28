using System.Globalization;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Vela.Core;

namespace Vela.Views;

/// <summary>动作分发（@ 开头的绑定命令）与菜单。</summary>
public sealed partial class MainWindow
{
    readonly Dictionary<string, Window> _windows = [];
    bool _menuOpen;

    public void Run(string cmd)
    {
        if (!cmd.StartsWith('@')) { _p.RunMpv(cmd); return; }
        var sp = cmd.IndexOf(' '); var name = sp < 0 ? cmd[1..] : cmd[1..sp]; var arg = sp < 0 ? "" : cmd[(sp + 1)..].Trim();
        switch (name)
        {
            case "open": Ui.Fire(PickFiles(L.T("打开文件", "Open file"), MediaTypes, f => _p.Open(f))); break;
            case "add-files": Ui.Fire(PickFiles(L.T("添加文件", "Add files"), MediaTypes, f => _p.Append(f))); break;
            case "open-folder": Ui.Fire(PickFolder()); break;
            case "open-url": Single("url", () => new OpenUrlDialog(u => _p.Open([u]))); break;
            case "load-subtitle": Ui.Fire(PickFiles(L.T("加载字幕", "Load subtitle"), SubTypes, f => { foreach (var x in f) _p.LoadSubtitle(x); })); break;
            case "load-audio": Ui.Fire(PickFiles(L.T("加载音轨", "Load audio"), MediaTypes, f => { foreach (var x in f) _p.Mpv.Command("audio-add", x); })); break;
            case "next": _p.Next(); break;
            case "previous": _p.Previous(); break;
            case "screenshot": _p.Screenshot(); break;
            case "rotate": { var r = ((int)_p.Mpv.GetDouble("video-rotate") + 90) % 360; _p.Mpv.Set("video-rotate", r); ShowOsd(L.T("旋转 ", "Rotate ") + r + "°", null); break; }
            case "scale": if (arg == "fit") FitWindow(1, true); else if (double.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out var k)) FitWindow(k); break;
            case "fullscreen":
                if (_pip) TogglePip(); if (_music) ToggleMusic();
                WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen; break;
            case "escape":
                if (_side.IsVisible) HideSide(); else if (_pip) TogglePip(); else if (WindowState == WindowState.FullScreen) WindowState = WindowState.Normal; break;
            case "ontop": Topmost = !Topmost; if (!_pip) _s.AlwaysOnTop = Topmost; LayoutOsc(); ShowOsd(Topmost ? L.T("窗口已置顶", "Always on top") : L.T("取消置顶", "Not on top"), null); break;
            case "playlist": if (!_side.IsVisible || _side.Child != _list || !_list.ShowingChapters) ShowSide(_list); _list.Show(false); break;
            case "chapters": if (!_side.IsVisible || _side.Child != _list || _list.ShowingChapters) ShowSide(_list); _list.Show(true); break;
            case "quick": { var tab = arg == "" ? _quick.Tab : arg; if (!_side.IsVisible || _side.Child != _quick || _quick.Tab == tab) ShowSide(_quick); _quick.Show(tab); break; }
            case "pip": TogglePip(); break;
            case "music": ToggleMusic(); break;
            case "goto": Single("goto", () => new GotoDialog(t => _p.Seek(t < 0 ? -t * _p.Duration : t))); break;
            case "history": Single("history", () => new HistoryWindow(_h, f => { _p.Open(f); BringToFront(); })); break;
            case "inspector": Single("inspector", () => new InspectorWindow(_p)); break;
            case "log": Single("log", () => new LogWindow(_p)); break;
            case "filters": Single("filters", () => new FilterWindow(_p)); break;
            case "find-subtitle": Single("subs", () => new SubtitleSearchWindow(_p)); break;
            case "settings": Single("settings", () => new SettingsWindow(_p, ApplyUiSettings)); break;
            case "check-update": Ui.Fire(CheckUpdate(true)); break;
            case "about": Single("about", () => new AboutDialog()); break;
            case "quit" or "close": Close(); break;
            default: ShowOsd(L.T("未知动作：", "Unknown action: ") + cmd, null); break;
        }
    }

    void ApplyUiSettings() { App.ApplyTheme(); _vol.Maximum = Math.Max(100, _s.MaxVolume); LayoutOsc(); UpdateTime(); }

    void Single(string key, Func<Window> make)
    {
        if (_windows.TryGetValue(key, out var w)) { w.Activate(); return; }
        w = make(); _windows[key] = w; w.Icon = Icon; w.Closed += (_, _) => _windows.Remove(key);
        w.Topmost = Topmost;
        w.Show(this);
    }

    /// <summary>手动检查总会给出结果；自动检查每天一次，只在有新版本时提示，失败时不打扰。</summary>
    public async Task CheckUpdate(bool manual)
    {
        if (!manual && (!_s.CheckUpdates || (DateTime.UtcNow - _s.LastUpdateCheck).Duration() < TimeSpan.FromHours(24))) return;
        if (manual) ShowOsd(L.T("正在检查更新…", "Checking for updates…"), null);
        UpdateInfo? u;
        try
        {
            using var http = OnlineSubtitles.CreateClient(_s);
            u = await new Updater(http).Latest();
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            if (manual) ShowOsd(L.T("检查更新失败，请检查网络或代理设置", "Could not check for updates. Check your connection or proxy."), null);
            return;
        }
        _s.LastUpdateCheck = DateTime.UtcNow; _s.Save();
        if (u == null || u.Version <= Updater.Current) { if (manual) ShowOsd(L.T("已是最新版本 ", "Up to date: ") + Updater.Current, null); return; }
        if (!manual)
        {
            if (u.Version.ToString() == _s.SkippedVersion) return;
            // 不打断全屏或画中画观看，等退出后再提示
            while (WindowState is WindowState.FullScreen or WindowState.Minimized || _pip) { await Task.Delay(2000); if (!IsVisible) return; }
        }
        if (IsVisible) Single("update", () => new UpdateDialog(u, _s, Close) { ShowActivated = manual });
    }

    static string[] Globs(params HashSet<string>[] s) => s.SelectMany(x => x).Select(e => "*." + e).ToArray();
    static FilePickerFileType[] MediaTypes => [new(L.T("媒体文件", "Media files")) { Patterns = Globs(Media.Video, Media.Audio, Media.Lists) }, new(L.T("所有文件", "All files")) { Patterns = ["*"] }];
    static FilePickerFileType[] SubTypes => [new(L.T("字幕文件", "Subtitle files")) { Patterns = Globs(Media.Subtitle) }, new(L.T("所有文件", "All files")) { Patterns = ["*"] }];

    async Task PickFiles(string title, FilePickerFileType[] types, Action<List<string>> done)
    {
        var r = await StorageProvider.OpenFilePickerAsync(new() { Title = title, AllowMultiple = true, FileTypeFilter = types });
        var f = r.Select(x => x.TryGetLocalPath()).OfType<string>().ToList();
        if (f.Count > 0) done(f);
    }
    async Task PickFolder()
    {
        var r = await StorageProvider.OpenFolderPickerAsync(new() { Title = L.T("打开文件夹", "Open folder") });
        if (r.FirstOrDefault()?.TryGetLocalPath() is { } d) _p.Open([d]);
    }

    MenuItem Item(string t, string cmd, bool check = false)
    {
        var key = Shortcuts.KeyFor(_s.KeyBindings, cmd);
        var m = new MenuItem { Header = t, Icon = check ? new TextBlock { Text = "✓" } : null };
        // 右侧仅展示快捷键文本，实际按键由 OnKey 统一处理
        if (key != "")
        {
            var k = Ui.Dim(key); k.Margin = new(24, 0, 0, 0); k.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center; DockPanel.SetDock(k, Dock.Right);
            m.Header = new DockPanel { Children = { k, new TextBlock { Text = t } } };
        }
        m.Click += (_, _) => Run(cmd); return m;
    }

    void OpenAt(Control at, PlacementMode mode, List<object> items)
    {
        var menu = new ContextMenu { ItemsSource = items, Placement = mode };
        _menuOpen = true; menu.Closed += (_, _) => { _menuOpen = false; RestartHide(); };
        menu.Open(at);
    }

    /// <summary>控制栏上的工具箱。</summary>
    void OpenTools() => OpenAt(_toolBtn, PlacementMode.TopEdgeAlignedRight,
    [
        Item(L.T("截图", "Screenshot"), "@screenshot"), Item(L.T("旋转 90°", "Rotate 90°"), "@rotate"), Item(L.T("设置 A-B 循环", "A-B loop"), "ab-loop"), new Separator(),
        Item(L.T("音乐模式", "Music mode"), "@music", _music), Item(L.T("在线查找字幕", "Search subtitles online"), "@find-subtitle"), new Separator(),
        Item(L.T("滤镜", "Filters"), "@filters"), Item(L.T("媒体信息", "Media inspector"), "@inspector"), Item(L.T("播放历史", "History"), "@history"),
    ]);

    void OpenMenu(bool atButton)
    {
        MenuItem A(string t, Action a, bool check = false) { var m = new MenuItem { Header = t, Icon = check ? new TextBlock { Text = "✓" } : null }; m.Click += (_, _) => a(); return m; }
        static MenuItem Sub(string t, params object[] items) => new() { Header = t, ItemsSource = items };
        object[] Tracks(string type, string prop)
        {
            var l = new List<object> { A(L.T("无", "None"), () => _p.SelectTrack(prop, null), !_p.Tracks.Any(t => t.Type == type && t.Selected)) };
            l.AddRange(_p.Tracks.Where(t => t.Type == type).Select(t => A(t.Display, () => _p.SelectTrack(prop, t.Id), t.Selected)));
            return [.. l];
        }
        var recent = _h.All().Take(12).Select(e => (object)A(e.Title != "" ? e.Title : Media.NameOf(e.Path), () => _p.Open([e.Path]))).ToArray();
        object S() => new Separator();
        var items = new List<object>
        {
            Item(_p.Paused || _p.Idle ? L.T("播放", "Play") : L.T("暂停", "Pause"), "cycle pause"), S(),
            Sub(L.T("打开", "Open"), Item(L.T("文件…", "File…"), "@open"), Item(L.T("文件夹…", "Folder…"), "@open-folder"), Item(L.T("网址…", "URL…"), "@open-url"), Sub(L.T("最近播放", "Recent"), recent.Length > 0 ? recent : [new MenuItem { Header = L.T("暂无", "None"), IsEnabled = false }])),
            Sub(L.T("播放", "Playback"), Item(L.T("停止", "Stop"), "stop"), Item(L.T("上一个", "Previous"), "@previous"), Item(L.T("下一个", "Next"), "@next"), S(),
                Item(L.T("快进 5 秒", "Forward 5 s"), "seek 5"), Item(L.T("快退 5 秒", "Back 5 s"), "seek -5"), Item(L.T("下一帧", "Next frame"), "frame-step"), Item(L.T("上一帧", "Previous frame"), "frame-back-step"), Item(L.T("跳转到时间…", "Jump to time…"), "@goto"), S(),
                Item(L.T("设置 A-B 循环", "A-B loop"), "ab-loop"), Item(L.T("单个循环", "Loop file"), "cycle-values loop-file inf no", _p.LoopFile != "no"), A(L.T("列表循环", "Loop playlist"), () => _p.Mpv.Set("loop-playlist", _p.LoopPlaylist == "no" ? "inf" : "no"), _p.LoopPlaylist != "no"), A(L.T("随机播放", "Shuffle"), _p.ToggleShuffle, _p.Shuffled), S(),
                Sub(L.T("速度", "Speed"), new[] { 0.5, 0.75, 1, 1.25, 1.5, 2, 3 }.Select(v => (object)A(v.ToString("0.##") + "x", () => _p.Mpv.Set("speed", v), Math.Abs(_p.Speed - v) < 0.001)).ToArray())),
            Sub(L.T("视频", "Video"), Sub(L.T("视频轨", "Track"), Tracks("video", "vid")), Item(L.T("截图", "Screenshot"), "@screenshot"), Item(L.T("旋转 90°", "Rotate 90°"), "@rotate"), Item(L.T("画面设置", "Video settings"), "@quick video"), S(),
                Item(L.T("半尺寸", "Half size"), "@scale 0.5"), Item(L.T("原始尺寸", "Actual size"), "@scale 1"), Item(L.T("双倍尺寸", "Double size"), "@scale 2"), Item(L.T("适应屏幕", "Fit to screen"), "@scale fit")),
            Sub(L.T("音频", "Audio"), Sub(L.T("音轨", "Track"), Tracks("audio", "aid")), Item(L.T("静音", "Mute"), "cycle mute", _p.Muted), Item(L.T("加载外部音轨…", "Load audio file…"), "@load-audio"), Item(L.T("音频设置", "Audio settings"), "@quick audio")),
            Sub(L.T("字幕", "Subtitles"), Sub(L.T("字幕轨", "Track"), Tracks("sub", "sid")), Item(L.T("加载字幕…", "Load file…"), "@load-subtitle"), Item(L.T("在线查找字幕…", "Search online…"), "@find-subtitle"), Item(L.T("显示/隐藏", "Show/hide"), "cycle sub-visibility"), Item(L.T("字幕设置", "Subtitle settings"), "@quick subtitle")),
            S(),
            Item(L.T("全屏", "Full screen"), "@fullscreen"), Item(L.T("画中画", "Picture in picture"), "@pip", _pip), Item(L.T("音乐模式", "Music mode"), "@music", _music), Item(L.T("窗口置顶", "Always on top"), "@ontop", Topmost),
            Item(L.T("播放列表", "Playlist"), "@playlist"), Item(L.T("章节", "Chapters"), "@chapters"), S(),
            Item(L.T("播放历史", "History"), "@history"),
            Sub(L.T("工具", "Tools"), Item(L.T("媒体信息", "Media inspector"), "@inspector"), Item(L.T("滤镜", "Filters"), "@filters"), Item(L.T("日志", "Log"), "@log")),
            Item(L.T("设置", "Settings"), "@settings"), Item(L.T("检查更新…", "Check for updates…"), "@check-update"), Item(L.T("关于", "About"), "@about"), Item(L.T("退出", "Quit"), "@quit"),
        };
        OpenAt(atButton ? _titleBar : _root, atButton ? PlacementMode.BottomEdgeAlignedLeft : PlacementMode.Pointer, items);
    }
}
