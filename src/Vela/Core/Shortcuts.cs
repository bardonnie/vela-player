namespace Vela.Core;

public static class Shortcuts
{
    static readonly (string, string)[] Table =
    [
        ("Space", "cycle pause"), ("P", "cycle pause"), ("Ctrl+.", "stop"),
        ("Right", "seek 5"), ("Left", "seek -5"), ("Ctrl+Alt+Right", "seek 60"), ("Ctrl+Alt+Left", "seek -60"),
        ("Alt+Right", "frame-step"), ("Alt+Left", "frame-back-step"), (".", "frame-step"), (",", "frame-back-step"),
        ("Shift+Left", "sub-seek -1"), ("Shift+Right", "sub-seek 1"),
        ("Ctrl+Right", "@next"), ("Ctrl+Left", "@previous"), ("PageUp", "add chapter -1"), ("PageDown", "add chapter 1"),
        ("Home", "seek 0 absolute"),
        ("Up", "add volume 5"), ("Down", "add volume -5"), ("Alt+Up", "add volume 1"), ("Alt+Down", "add volume -1"), ("M", "cycle mute"),
        ("[", "multiply speed 1/1.1"), ("]", "multiply speed 1.1"), ("Ctrl+[", "multiply speed 0.5"), ("Ctrl+]", "multiply speed 2.0"), ("Backspace", "set speed 1.0"),
        ("Ctrl+L", "ab-loop"), ("Ctrl+Shift+L", "cycle-values loop-file inf no"),
        ("Z", "add sub-delay -0.1"), ("X", "add sub-delay 0.1"), ("C", "set sub-delay 0"),
        ("Shift+Z", "add sub-delay -0.5"), ("Shift+X", "add sub-delay 0.5"), ("V", "cycle sub-visibility"),
        ("Shift+9", "add audio-delay -0.1"), ("Shift+0", "add audio-delay 0.1"), ("Shift+-", "set audio-delay 0"),
        ("Ctrl+Alt+V", "cycle video"), ("Ctrl+Alt+S", "cycle sub"), ("Ctrl+Alt+A", "cycle audio"), ("R", "@rotate"),
        ("Ctrl+0", "@scale 0.5"), ("Ctrl+1", "@scale 1"), ("Ctrl+2", "@scale 2"), ("Ctrl+3", "@scale fit"),
        ("F", "@fullscreen"), ("F11", "@fullscreen"), ("Enter", "@fullscreen"), ("Escape", "@escape"), ("Ctrl+T", "@ontop"),
        ("Ctrl+O", "@open"), ("Ctrl+Shift+O", "@open-folder"), ("Ctrl+U", "@open-url"), ("Ctrl+S", "@screenshot"),
        ("Ctrl+P", "@playlist"), ("Ctrl+Shift+C", "@chapters"), ("Ctrl+E", "@quick video"), ("Ctrl+Shift+A", "@quick audio"), ("Ctrl+Shift+S", "@quick subtitle"),
        ("Ctrl+Shift+P", "@pip"), ("Ctrl+M", "@music"), ("Ctrl+H", "@history"), ("Ctrl+I", "@inspector"), ("Ctrl+D", "@find-subtitle"),
        ("Ctrl+,", "@settings"), ("Ctrl+W", "@close"), ("Ctrl+Q", "@quit"),
        ("MediaPlayPause", "cycle pause"), ("MediaNextTrack", "@next"), ("MediaPreviousTrack", "@previous"), ("MediaStop", "stop"),
    ];

    public static List<Shortcut> Defaults() => Table.Select(t => new Shortcut { Key = t.Item1, Command = t.Item2 }).ToList();

    /// <summary>统一写法：修饰键按 Ctrl+Alt+Shift+Win 排序，单字母大写。</summary>
    public static string Normalize(string key)
    {
        key = key.Trim();
        if (key.Length == 0) return "";
        string main; string[] mods;
        if (key == "+") { main = "+"; mods = []; }
        else if (key.EndsWith("++")) { main = "+"; mods = key[..^2].Split('+'); }
        else { var parts = key.Split('+'); main = parts[^1]; mods = parts[..^1]; }
        bool Has(params string[] n) => mods.Any(m => n.Contains(m.Trim(), StringComparer.OrdinalIgnoreCase));
        var r = "";
        if (Has("Ctrl", "Control")) r += "Ctrl+";
        if (Has("Alt")) r += "Alt+";
        if (Has("Shift")) r += "Shift+";
        if (Has("Win", "Meta", "Cmd")) r += "Win+";
        main = main.Trim();
        return r + (main.Length == 1 ? main.ToUpperInvariant() : main);
    }

    public static string? Find(IEnumerable<Shortcut> list, string key)
    {
        var k = Normalize(key);
        return list.LastOrDefault(b => string.Equals(Normalize(b.Key), k, StringComparison.OrdinalIgnoreCase))?.Command;
    }

    public static string KeyFor(IEnumerable<Shortcut> list, string command) =>
        list.FirstOrDefault(b => b.Command == command)?.Key ?? "";
}
