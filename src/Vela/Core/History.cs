using System.Text.Json;

namespace Vela.Core;

public sealed class HistoryEntry
{
    public string Path { get; set; } = "";
    public string Title { get; set; } = "";
    public double Duration { get; set; }
    public double Position { get; set; }
    public DateTime LastPlayed { get; set; }
}

/// <summary>播放历史与续播位置。会被 UI 线程和 mpv 事件线程同时访问，故加锁。</summary>
public sealed class History
{
    readonly string _file;
    readonly object _lock = new();
    readonly Dictionary<string, HistoryEntry> _items = new(OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
    public event Action? Changed;

    public History(string file)
    {
        _file = file;
        if (!File.Exists(file)) return;
        try
        {
            foreach (var e in JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(file), Settings.Json) ?? [])
                _items[e.Path] = e;
        }
        catch (JsonException) { File.Copy(file, file + ".broken", true); }
    }

    public List<HistoryEntry> All() { lock (_lock) return _items.Values.OrderByDescending(e => e.LastPlayed).ToList(); }

    public void Record(string path, string title, double duration, double position)
    {
        lock (_lock) _items[path] = new HistoryEntry { Path = path, Title = title, Duration = duration, Position = position, LastPlayed = DateTime.Now };
        Save(); Changed?.Invoke();
    }

    /// <summary>可续播的位置；太靠前或已基本看完则返回 0。</summary>
    public double ResumePosition(string path)
    {
        lock (_lock)
            return _items.TryGetValue(path, out var e) && e.Duration > 60 && e.Position > 10 && e.Position < e.Duration * 0.97 ? e.Position : 0;
    }

    public void Remove(IEnumerable<string> paths) { lock (_lock) foreach (var p in paths) _items.Remove(p); Save(); Changed?.Invoke(); }
    public void Clear() { lock (_lock) _items.Clear(); Save(); Changed?.Invoke(); }

    void Save()
    {
        try { lock (_lock) AppPaths.WriteAtomic(_file, JsonSerializer.Serialize(All(), Settings.Json)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine("history: " + e.Message); }
    }
}
