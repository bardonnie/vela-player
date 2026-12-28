using System.Globalization;
using Vela.Mpv;

namespace Vela.Core;

/// <summary>播放核心：把 mpv 属性镜像成 UI 可用的状态，并提供高层操作。
/// 状态字段与 Changed 事件都只在 UI 线程（由 post 指定）上更新。</summary>
public sealed class PlayerCore : IDisposable
{
    public readonly MpvClient Mpv = new();
    public readonly Settings Settings;
    public readonly History History;
    readonly Action<Action> _post;
    readonly Dictionary<string, object?> _pending = [];
    readonly List<string> _log = [];
    bool _flushQueued, _disposed;

    public string FilePath { get; private set; } = "";
    public string Title { get; private set; } = "";
    public double Position { get; private set; }
    public double Duration { get; private set; }
    public double CacheEnd { get; private set; }
    public bool Paused { get; private set; } = true;
    public bool Idle { get; private set; } = true;
    public bool Buffering { get; private set; }
    public bool Seekable { get; private set; }
    public double Volume { get; private set; }
    public bool Muted { get; private set; }
    public double Speed { get; private set; } = 1;
    public string LoopFile { get; private set; } = "no";
    public string LoopPlaylist { get; private set; } = "no";
    public double? LoopA { get; private set; }
    public double? LoopB { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public long CurrentChapter { get; private set; } = -1;
    public List<Track> Tracks { get; private set; } = [];
    public List<PlaylistItem> Playlist { get; private set; } = [];
    public List<Chapter> Chapters { get; private set; } = [];
    public Dictionary<string, object?> Metadata { get; private set; } = [];
    public bool Shuffled { get; private set; }

    public bool HasFile => !Idle && FilePath != "";
    public bool HasVideo => Tracks.Any(t => t is { Type: "video", Selected: true, AlbumArt: false });
    public bool HasAlbumArt => Tracks.Any(t => t is { Type: "video", AlbumArt: true });
    public bool IsAudioOnly => HasFile && Tracks.Any(t => t.Type == "audio") && !Tracks.Any(t => t is { Type: "video", AlbumArt: false });

    /// <summary>参数为发生变化的状态名。</summary>
    public event Action<string>? Changed;
    public event Action? FileLoaded;
    /// <summary>屏幕提示：文字与可选进度 (0-1)。</summary>
    public event Action<string, double?>? Osd;

    public PlayerCore(Settings settings, History history, Action<Action> post, Action<MpvClient>? configure = null)
    {
        Settings = settings; History = history; _post = post;
        var m = Mpv;
        m.Option("vo", "libmpv");
        m.Option("idle", "yes");
        m.Option("keep-open", "yes");
        m.Option("osc", "no");
        m.Option("osd-level", "0");
        m.DisableBuiltinScripts();
        // 针对单个文件的调整不带到下一个文件
        m.Option("reset-on-next-file", "video-rotate,video-crop,video-aspect-override,ab-loop-a,ab-loop-b,sub-delay,audio-delay");
        if (settings.UseMpvConfig) m.Option("load-auto-profiles", "auto");
        m.Option("input-default-bindings", "no");
        m.Option("input-vo-keyboard", "no");
        m.Option("input-media-keys", "no");
        m.Option("terminal", "no");
        m.Option("audio-client-name", "Vela");
        m.Option("force-window", "no");
        m.Option("sub-auto", "fuzzy");
        m.Option("sub-file-paths", "sub:subs:subtitles:字幕");
        m.Option("audio-file-auto", "exact");
        m.Option("ytdl", "yes");
        m.Option("hr-seek", "yes");
        m.Option("volume", Num(settings.Volume));
        m.Option("mute", settings.Muted ? "yes" : "no");
        m.Option("config-dir", AppPaths.Mpv);
        m.Option("config", settings.UseMpvConfig ? "yes" : "no");
        foreach (var (k, v) in SettingOptions(settings)) m.Option(k, v);
        foreach (var line in settings.ExtraOptions.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith('#')) continue;
            var kv = line.TrimStart('-').Split('=', 2);
            if (!m.Option(kv[0].Trim(), kv.Length > 1 ? kv[1].Trim() : "yes")) AddLog("vela", "warn", "bad option: " + line);
        }
        configure?.Invoke(m);

        m.OnLoadHook = OnLoad;
        m.PropertyChanged += OnProperty;
        m.StartFile += () => _post(() => { Position = 0; CacheEnd = 0; Raise("position"); });
        m.FileLoaded += () =>
        {
            // 属性通知可能晚于本事件，先取好关键属性，保证处理 FileLoaded 时状态已是新文件的
            var snap = new (string, object?)[] { ("path", m.Get("path")), ("media-title", m.Get("media-title")), ("duration", m.GetDouble("duration")), ("idle-active", false), ("track-list", m.GetNode("track-list")) };
            _post(() => { if (_disposed) return; foreach (var (k, v) in snap) Apply(k, v); FileLoaded?.Invoke(); });
        };
        // 首帧输出后再读尺寸：更早的事件里可能还是上一个文件的值
        m.PlaybackRestart += () =>
        {
            int w = (int)m.GetDouble("dwidth"), h = (int)m.GetDouble("dheight");
            if (w > 0 && h > 0) _post(() => { if (_disposed) return; Width = w; Height = h; Raise("first-frame"); });
        };
        m.EndFile += (reason, err) =>
        {
            if (reason == 4) _post(() => ShowOsd(L.T("无法播放：", "Cannot play: ") + err));
        };
        m.Log += AddLog;
        m.Initialize();

        foreach (var (n, f) in Observed) m.Observe(n, f);
        ApplyEqualizer();
    }

    static readonly (string, MpvFormat)[] Observed =
    [
        ("path", MpvFormat.String), ("media-title", MpvFormat.String), ("time-pos", MpvFormat.Double), ("duration", MpvFormat.Double),
        ("demuxer-cache-time", MpvFormat.Double), ("pause", MpvFormat.Flag), ("idle-active", MpvFormat.Flag), ("paused-for-cache", MpvFormat.Flag),
        ("seekable", MpvFormat.Flag), ("eof-reached", MpvFormat.Flag),
        ("volume", MpvFormat.Double), ("mute", MpvFormat.Flag), ("speed", MpvFormat.Double), ("loop-file", MpvFormat.String), ("loop-playlist", MpvFormat.String),
        ("ab-loop-a", MpvFormat.String), ("ab-loop-b", MpvFormat.String), ("dwidth", MpvFormat.Int64), ("dheight", MpvFormat.Int64),
        ("chapter", MpvFormat.Int64), ("track-list", MpvFormat.Node), ("playlist", MpvFormat.Node), ("chapter-list", MpvFormat.Node),
        ("metadata", MpvFormat.Node), ("vf", MpvFormat.String), ("af", MpvFormat.String),
        ("sub-delay", MpvFormat.Double), ("audio-delay", MpvFormat.Double), ("sub-visibility", MpvFormat.Flag), ("sub-scale", MpvFormat.Double), ("sub-pos", MpvFormat.Double),
        ("audio-device-list", MpvFormat.Node),
    ];

    static string Num(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>设置项到 mpv 选项的映射；初始化和运行时修改共用。</summary>
    public static IEnumerable<(string, string)> SettingOptions(Settings s)
    {
        yield return ("volume-max", Num(Math.Max(100, s.MaxVolume)));
        yield return ("hwdec", s.HwDec);
        yield return ("audio-device", s.AudioDevice == "" ? "auto" : s.AudioDevice);
        yield return ("alang", s.AudioLang);
        yield return ("slang", s.SubLang);
        yield return ("sub-font", s.SubFont == "" ? "sans-serif" : s.SubFont);
        yield return ("sub-font-size", Num(s.SubFontSize));
        yield return ("sub-color", s.SubColor);
        yield return ("sub-border-color", s.SubBorderColor);
        yield return ("sub-border-size", Num(s.SubBorderSize));
        yield return ("sub-bold", s.SubBold ? "yes" : "no");
        yield return ("sub-codepage", s.SubEncoding == "" ? "auto" : s.SubEncoding);
        yield return ("cache-secs", Num(Math.Max(1, s.CacheSeconds)));
        yield return ("http-proxy", s.Proxy);
        if (s.UserAgent != "") yield return ("user-agent", s.UserAgent);
        yield return ("ytdl-format", s.YtdlFormat);
        if (s.YtdlPath != "") yield return ("script-opts", "ytdl_hook-ytdl_path=" + s.YtdlPath);
        yield return ("screenshot-format", s.ScreenshotFormat);
        yield return ("screenshot-directory", ScreenshotDir(s));
        yield return ("screenshot-template", "%F-%wH.%wM.%wS.%wT");
    }

    public static string ScreenshotDir(Settings s) => s.ScreenshotDir != "" ? s.ScreenshotDir
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Vela");

    public void ApplySettings()
    {
        foreach (var (k, v) in SettingOptions(Settings)) Mpv.Set(k, v);
        Settings.Save();
    }

    void OnLoad()
    {
        var path = Mpv.Get("path");
        if (path == null || !Settings.ResumePlayback) return;
        var pos = History.ResumePosition(path);
        if (pos > 0) Mpv.SetSync("file-local-options/start", Num(pos));
    }

    // ---- 状态同步 ----

    void OnProperty(string name, object? value)
    {
        lock (_pending)
        {
            _pending[name] = value;
            if (_flushQueued) return;
            _flushQueued = true;
        }
        _post(Flush);
    }

    void Flush()
    {
        KeyValuePair<string, object?>[] items;
        lock (_pending) { items = [.. _pending]; _pending.Clear(); _flushQueued = false; }
        if (_disposed) return;
        foreach (var (k, v) in items) Apply(k, v);
    }

    readonly HashSet<string> _seen = [];

    void Apply(string name, object? v)
    {
        double d = v is double x ? x : 0;
        bool b = v is true;
        // 每个属性的首次通知是初始值，不弹提示
        bool notify = !_seen.Add(name);
        switch (name)
        {
            case "path":
                FilePath = v as string ?? ""; break;
            case "media-title": Title = v as string ?? ""; break;
            case "time-pos": if (v != null) Position = d; name = "position"; break;
            case "duration": Duration = d; break;
            case "demuxer-cache-time": CacheEnd = d; name = "position"; break;
            case "pause": Paused = b; break;
            case "idle-active": Idle = b; break;
            case "paused-for-cache": Buffering = b; break;
            case "seekable": Seekable = b; break;
            case "volume":
                Volume = d; Settings.Volume = d;
                if (notify) ShowOsd(L.T("音量 ", "Volume ") + Math.Round(d) + "%", d / Math.Max(100, Settings.MaxVolume));
                break;
            case "mute":
                Muted = b; Settings.Muted = b;
                if (notify) ShowOsd(b ? L.T("已静音", "Muted") : L.T("取消静音", "Unmuted"));
                break;
            case "speed":
                Speed = d;
                if (notify) ShowOsd(L.T("速度 ", "Speed ") + d.ToString("0.##") + "x");
                break;
            case "loop-file": LoopFile = v as string ?? "no"; name = "loop"; break;
            case "loop-playlist": LoopPlaylist = v as string ?? "no"; name = "loop"; break;
            case "ab-loop-a":
                LoopA = ParseLoop(v); name = "abloop";
                if (notify && LoopA is { } a) ShowOsd(L.T("循环起点 A ", "Loop A ") + Media.Time(a));
                break;
            case "ab-loop-b":
                LoopB = ParseLoop(v); name = "abloop";
                if (notify) ShowOsd(LoopB is { } e ? L.T("循环终点 B ", "Loop B ") + Media.Time(e) : L.T("取消 A-B 循环", "A-B loop cleared"));
                break;
            case "dwidth": Width = (int)(v as long? ?? 0); name = "size"; break;
            case "dheight": Height = (int)(v as long? ?? 0); name = "size"; break;
            case "chapter": CurrentChapter = v as long? ?? -1; break;
            case "track-list": Tracks = Track.Parse(v); name = "tracks"; break;
            case "playlist": Playlist = PlaylistItem.Parse(v); break;
            case "chapter-list": Chapters = Chapter.Parse(v); name = "chapters"; break;
            case "metadata": Metadata = v as Dictionary<string, object?> ?? []; break;
            case "sub-delay": if (notify) ShowOsd(L.T("字幕延迟 ", "Subtitle delay ") + d.ToString("0.0##") + "s"); break;
            case "audio-delay": if (notify) ShowOsd(L.T("音频延迟 ", "Audio delay ") + d.ToString("0.0##") + "s"); break;
            case "sub-visibility": if (notify) ShowOsd(b ? L.T("显示字幕", "Subtitles on") : L.T("隐藏字幕", "Subtitles off")); break;
        }
        Raise(name);
    }

    static double? ParseLoop(object? v) => double.TryParse(v as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    void Raise(string n) => Changed?.Invoke(n);
    public void ShowOsd(string text, double? progress = null) => Osd?.Invoke(text, progress);

    void AddLog(string prefix, string level, string text)
    {
        lock (_log) { _log.Add($"{DateTime.Now:HH:mm:ss} [{level}] {prefix}: {text}"); if (_log.Count > 2000) _log.RemoveRange(0, 500); }
    }
    public string LogText() { lock (_log) return string.Join('\n', _log); }

    // ---- 操作 ----

    /// <summary>打开一组文件/文件夹/URL，替换当前列表。</summary>
    public void Open(IEnumerable<string> inputs, int playIndex = 0)
    {
        var given = inputs.ToList();
        var subs = given.Where(p => !Media.IsUrl(p) && Media.IsSubtitle(p)).ToList();
        var files = Media.Expand(given.Except(subs));
        if (files.Count == 0)
        {
            if (subs.Count > 0 && HasFile) foreach (var s in subs) LoadSubtitle(s);
            else ShowOsd(L.T("没有可播放的文件", "Nothing playable"));
            return;
        }
        SavePosition();
        Shuffled = false;
        if (files.Count == 1 && Settings.AutoLoadSiblings && !Media.IsUrl(files[0]) && Media.IsPlayable(files[0]) && File.Exists(files[0]))
        {
            var sib = Media.Siblings(files[0]);
            var cmp = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            var at = sib.FindIndex(f => string.Equals(f, Path.GetFullPath(files[0]), cmp));
            if (at >= 0) { files = sib; playIndex = at; }
        }
        playIndex = Math.Clamp(playIndex, 0, files.Count - 1);
        // 先播放目标文件，再把其余文件补到前后，避免先闪过第一个文件
        Mpv.Command("loadfile", files[playIndex], "replace");
        for (int i = playIndex + 1; i < files.Count; i++) Mpv.Command("loadfile", files[i], "append");
        for (int i = 0; i < playIndex; i++) Mpv.Command("loadfile", files[i], "insert-at", i.ToString());
        Mpv.Set("pause", false);
        if (subs.Count > 0)
        {
            void Once() { FileLoaded -= Once; foreach (var s in subs) LoadSubtitle(s); }
            FileLoaded += Once;
        }
    }

    public void Append(IEnumerable<string> inputs, bool next = false)
    {
        var files = Media.Expand(inputs).Where(p => Media.IsUrl(p) || !Media.IsSubtitle(p)).ToList();
        if (files.Count == 0) return;
        if (Playlist.Count == 0) { Open(files); return; }
        int at = Playlist.FindIndex(p => p.Current) + 1;
        foreach (var f in files)
            if (next) Mpv.Command("loadfile", f, "insert-at", (at++).ToString()); else Mpv.Command("loadfile", f, "append");
        ShowOsd(L.T($"已添加 {files.Count} 个文件", $"Added {files.Count} file(s)"));
    }

    public void TogglePause()
    {
        // keep-open 停在结尾时，再次播放应从头开始
        if (Paused && Duration > 0 && Mpv.Get("eof-reached") == "yes") Mpv.Command("seek", "0", "absolute");
        Mpv.Set("pause", !Paused);
    }
    public void Seek(double seconds, bool exact = true) => Mpv.Command("seek", Num(seconds), exact ? "absolute+exact" : "absolute+keyframes");
    public void SeekBy(double delta)
    {
        if (!HasFile) return;
        Mpv.Command("seek", Num(delta), "relative+exact");
        var t = Math.Clamp(Position + delta, 0, Math.Max(Duration, 0));
        ShowOsd($"{Media.Time(t)} / {Media.Time(Duration)}", Duration > 0 ? t / Duration : null);
    }
    public void Next() { SavePosition(); Mpv.Command("playlist-next"); }
    public void Previous() { SavePosition(); Mpv.Command("playlist-prev"); }
    public void PlayIndex(int i) { SavePosition(); Mpv.Command("playlist-play-index", i.ToString()); Mpv.Set("pause", false); }
    public void Stop() { SavePosition(); Mpv.Command("stop"); }
    public void SetVolume(double v) => Mpv.Set("volume", Math.Clamp(v, 0, Math.Max(100, Settings.MaxVolume)));
    public void LoadSubtitle(string path, bool secondary = false)
    {
        Mpv.Command("sub-add", path, secondary ? "auto" : "select");
        ShowOsd(L.T("已加载字幕 ", "Subtitle loaded ") + Media.NameOf(path));
    }
    public void SelectTrack(string kind, long? id) => Mpv.Set(kind, id?.ToString() ?? "no");
    public void ToggleShuffle()
    {
        Shuffled = !Shuffled;
        Mpv.Command(Shuffled ? "playlist-shuffle" : "playlist-unshuffle");
        Raise("loop");
        ShowOsd(Shuffled ? L.T("随机播放", "Shuffle on") : L.T("顺序播放", "Shuffle off"));
    }
    /// <summary>不循环 → 列表循环 → 单曲循环。</summary>
    public void CycleLoop()
    {
        if (LoopFile != "no") { Mpv.Set("loop-file", "no"); Mpv.Set("loop-playlist", "no"); ShowOsd(L.T("不循环", "Loop off")); }
        else if (LoopPlaylist != "no") { Mpv.Set("loop-playlist", "no"); Mpv.Set("loop-file", "inf"); ShowOsd(L.T("单个循环", "Loop file")); }
        else { Mpv.Set("loop-playlist", "inf"); ShowOsd(L.T("列表循环", "Loop playlist")); }
    }
    public string? Screenshot()
    {
        if (!HasFile) return null;
        var dir = ScreenshotDir(Settings);
        Directory.CreateDirectory(dir);
        Mpv.Command("screenshot", Settings.ScreenshotSubs ? "subtitles" : "video");
        ShowOsd(L.T("截图已保存到 ", "Screenshot saved to ") + dir);
        return dir;
    }

    public static readonly int[] EqBands = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];
    public static string EqualizerFilter(double[] gains) => "@vela_eq:lavfi=[" + string.Join(",",
        EqBands.Select((f, i) => $"equalizer=f={f}:t=o:w=1:g={Num(gains[i])}")) + "]";
    public void ApplyEqualizer()
    {
        if (Settings.Equalizer.All(g => g == 0)) { if (Mpv.Get("af")?.Contains("vela_eq") == true) Mpv.Command("af", "remove", "@vela_eq"); }
        else Mpv.Command("af", "add", EqualizerFilter(Settings.Equalizer));
    }

    /// <summary>执行按键绑定中的 mpv 命令。</summary>
    public void RunMpv(string command)
    {
        if (command.Trim() == "cycle pause") { TogglePause(); return; }
        if (command.Trim() == "stop") { Stop(); return; }
        var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && parts[0] == "seek" && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) { SeekBy(d); return; }
        Task.Run(() => { if (Mpv.CommandString(command) is { } err) AddLog("vela", "warn", $"{command}: {err}"); });
    }

    public void SavePosition()
    {
        if (!HasFile || !Settings.KeepHistory || Duration <= 0) return;
        History.Record(FilePath, Title, Duration, Position);
    }

    /// <summary>文件刚打开时写入历史，保留已有的续播位置。</summary>
    public void RecordOpened()
    {
        if (HasFile && Settings.KeepHistory) History.Record(FilePath, Title, Duration, History.ResumePosition(FilePath));
    }

    public void Dispose()
    {
        if (_disposed) return;
        SavePosition(); Settings.Save();
        _disposed = true;
        Mpv.Dispose();
    }
}
