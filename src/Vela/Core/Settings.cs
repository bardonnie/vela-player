using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vela.Core;

public sealed class Shortcut
{
    public string Key { get; set; } = "";
    /// <summary>以 @ 开头的是播放器动作，其余按 mpv 命令执行。</summary>
    public string Command { get; set; } = "";
}

public sealed class SavedFilter
{
    public string Name { get; set; } = "";
    public string Filter { get; set; } = "";
    public bool IsAudio { get; set; }
}

public sealed class Settings
{
    // 通用
    public string Language { get; set; } = "auto";
    public string Theme { get; set; } = "dark";
    public bool ResumePlayback { get; set; } = true;
    public bool KeepHistory { get; set; } = true;
    public bool AutoLoadSiblings { get; set; } = true;
    public bool SingleInstance { get; set; } = true;
    public bool PauseOnMinimize { get; set; }
    public bool AutoMusicMode { get; set; } = true;
    public bool CheckUpdates { get; set; } = true;
    public DateTime LastUpdateCheck { get; set; }
    public string SkippedVersion { get; set; } = "";
    public bool AlwaysOnTop { get; set; }
    public bool ResizeToVideo { get; set; } = true;
    public string ScreenshotDir { get; set; } = "";
    public string ScreenshotFormat { get; set; } = "png";
    public bool ScreenshotSubs { get; set; } = true;
    // 界面
    /// <summary>docked：标题栏和控制栏固定在画面上下；floating：悬浮在画面上。1.4 及以前用 OscStyle，默认值不同，故不沿用。</summary>
    public string ControlBar { get; set; } = "docked";
    public double OscHideDelay { get; set; } = 2.5;
    public bool ShowRemaining { get; set; }
    public bool ShowThumbnails { get; set; } = true;
    public string ClickAction { get; set; } = "pause";
    public string WheelAction { get; set; } = "volume";
    public double SeekStep { get; set; } = 5;
    // 视频 / 音频
    public string HwDec { get; set; } = "auto-safe";
    public string AudioDevice { get; set; } = "auto";
    public string AudioLang { get; set; } = "";
    public double Volume { get; set; } = 80;
    public bool Muted { get; set; }
    public double MaxVolume { get; set; } = 130;
    public double[] Equalizer { get; set; } = new double[10];
    // 字幕
    public string SubLang { get; set; } = "zh,chi,zho,en,eng";
    public string SubFont { get; set; } = "";
    public double SubFontSize { get; set; } = 42;
    public string SubColor { get; set; } = "#FFFFFF";
    public string SubBorderColor { get; set; } = "#000000";
    public double SubBorderSize { get; set; } = 2.5;
    public bool SubBold { get; set; }
    public string SubEncoding { get; set; } = "auto";
    public string OpenSubtitlesKey { get; set; } = "";
    public string AssrtToken { get; set; } = "";
    // 网络
    public string Proxy { get; set; } = "";
    public string UserAgent { get; set; } = "";
    public double CacheSeconds { get; set; } = 60;
    public string YtdlPath { get; set; } = "";
    public string YtdlFormat { get; set; } = "";
    // 高级
    public bool UseMpvConfig { get; set; }
    public string ExtraOptions { get; set; } = "";
    public List<Shortcut> KeyBindings { get; set; } = [];
    public List<SavedFilter> Filters { get; set; } = [];

    [JsonIgnore] public string? FilePath;

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Settings Load(string path)
    {
        Settings? s = null;
        if (File.Exists(path))
        {
            try { s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json); }
            catch (JsonException) { File.Copy(path, path + ".broken", true); }
        }
        s ??= new Settings();
        s.FilePath = path;
        if (s.KeyBindings.Count == 0) s.KeyBindings = Shortcuts.Defaults();
        if (s.Equalizer.Length != 10) s.Equalizer = new double[10];
        return s;
    }

    public void Save()
    {
        if (FilePath != null) AppPaths.WriteAtomic(FilePath, JsonSerializer.Serialize(this, Json));
    }
}
