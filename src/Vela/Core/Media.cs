using System.Globalization;
using System.Text.RegularExpressions;

namespace Vela.Core;

public sealed record Track(long Id, string Type, string Title, string Lang, string Codec, bool Selected, bool External, bool AlbumArt, bool Default, int MainSelection)
{
    public string Display
    {
        get
        {
            var parts = new List<string> { "#" + Id };
            if (Title != "") parts.Add(Title);
            if (Lang != "") parts.Add("[" + Lang + "]");
            if (Codec != "") parts.Add("(" + Codec + ")");
            if (External) parts.Add(L.T("外部", "external"));
            return string.Join(" ", parts);
        }
    }

    public static List<Track> Parse(object? node) => Node.Maps(node).Select(m => new Track(
        m.Long("id"), m.Str("type"), m.Str("title"), m.Str("lang"), m.Str("codec"), m.Bool("selected"),
        m.Bool("external"), m.Bool("albumart"), m.Bool("default"), (int)m.Long("main-selection", -1))).ToList();
}

public sealed record PlaylistItem(int Index, string Path, string Title, bool Current)
{
    public string Display => Title != "" ? Title : Media.NameOf(Path);
    public static List<PlaylistItem> Parse(object? node) => Node.Maps(node)
        .Select((m, i) => new PlaylistItem(i, m.Str("filename"), m.Str("title"), m.Bool("current"))).ToList();
}

public sealed record Chapter(int Index, string Title, double Time)
{
    public string Display => Title != "" ? Title : L.T("章节 ", "Chapter ") + (Index + 1);
    public static List<Chapter> Parse(object? node) => Node.Maps(node)
        .Select((m, i) => new Chapter(i, m.Str("title"), m.Dbl("time"))).ToList();
}

public static class Node
{
    public static IEnumerable<Dictionary<string, object?>> Maps(object? n) =>
        (n as List<object?>)?.OfType<Dictionary<string, object?>>() ?? [];
    public static string Str(this Dictionary<string, object?> m, string k) => m.GetValueOrDefault(k)?.ToString() ?? "";
    public static bool Bool(this Dictionary<string, object?> m, string k) => m.GetValueOrDefault(k) is true;
    public static long Long(this Dictionary<string, object?> m, string k, long d = 0) => m.GetValueOrDefault(k) switch { long l => l, double x => (long)x, _ => d };
    public static double Dbl(this Dictionary<string, object?> m, string k) => m.GetValueOrDefault(k) switch { double x => x, long l => l, _ => 0 };
}

public static partial class Media
{
    static HashSet<string> Set(string s) => new(s.Split(' '), StringComparer.OrdinalIgnoreCase);
    public static readonly HashSet<string> Video = Set("mkv mp4 avi mov m4v wmv flv webm ts m2ts mts mpg mpeg vob ogv rm rmvb 3gp 3g2 asf f4v divx mxf y4m hevc h264 264 265");
    public static readonly HashSet<string> Audio = Set("mp3 flac m4a aac ogg opus wav wma ape alac aiff aif dsf dff mka ac3 dts tta wv mid amr");
    public static readonly HashSet<string> Subtitle = Set("srt ass ssa sub idx vtt sup smi txt lrc ttml");
    public static readonly HashSet<string> Lists = Set("m3u m3u8 pls cue");

    public static string Ext(string p) => Path.GetExtension(p).TrimStart('.');
    public static bool IsUrl(string p) => p.Contains("://");
    public static bool IsPlayable(string p) => Video.Contains(Ext(p)) || Audio.Contains(Ext(p));
    public static bool IsSubtitle(string p) => Subtitle.Contains(Ext(p));

    public static string NameOf(string p)
    {
        if (IsUrl(p)) return Uri.TryCreate(p, UriKind.Absolute, out var u) && u.Segments.Length > 1 ? Uri.UnescapeDataString(u.Segments[^1].TrimEnd('/')) : p;
        var n = Path.GetFileName(p.TrimEnd('/', '\\'));
        return n == "" ? p : n;
    }

    public static string Time(double s, bool withHours = false)
    {
        if (double.IsNaN(s) || double.IsInfinity(s)) s = 0;
        var neg = s < 0; s = Math.Abs(s);
        long t = (long)s;
        var r = t >= 3600 || withHours ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60:00}:{t % 60:00}";
        return neg ? "-" + r : r;
    }

    /// <summary>解析 "1:02:03"、"62:03"、"90"、"50%" 这类跳转输入，百分比返回负的占比。</summary>
    public static double? ParseTime(string text)
    {
        text = text.Trim().Replace('：', ':');
        if (text.EndsWith('%'))
            return double.TryParse(text[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var pc) && pc is >= 0 and <= 100 ? -pc / 100 : null;
        double total = 0;
        var parts = text.Split(':');
        if (parts.Length > 3) return null;
        foreach (var p in parts)
        {
            if (!double.TryParse(p, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)) return null;
            total = total * 60 + v;
        }
        return total;
    }

    public static int NaturalCompare(string a, string b)
    {
        var x = Chunk().Matches(a); var y = Chunk().Matches(b);
        for (int i = 0; i < Math.Min(x.Count, y.Count); i++)
        {
            string p = x[i].Value, q = y[i].Value; int c;
            if (char.IsAsciiDigit(p[0]) && char.IsAsciiDigit(q[0]))
            {
                var pt = p.TrimStart('0'); var qt = q.TrimStart('0');
                c = pt.Length != qt.Length ? pt.Length - qt.Length : string.CompareOrdinal(pt, qt);
            }
            else c = string.Compare(p, q, StringComparison.CurrentCultureIgnoreCase);
            if (c != 0) return c;
        }
        return x.Count - y.Count;
    }

    [GeneratedRegex("[0-9]+|[^0-9]+")] private static partial Regex Chunk();

    /// <summary>展开文件夹（递归）并按自然顺序排序，仅保留可播放文件。</summary>
    public static List<string> Expand(IEnumerable<string> inputs)
    {
        var r = new List<string>();
        foreach (var p in inputs)
        {
            if (!IsUrl(p) && Directory.Exists(p))
            {
                var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 8 };
                r.AddRange(Directory.EnumerateFiles(p, "*", opt).Where(f => IsPlayable(f) && !Path.GetFileName(f).StartsWith("._")).Order(Comparer<string>.Create(NaturalCompare)));
            }
            else r.Add(p);
        }
        return r;
    }

    /// <summary>同目录中同类型的文件，用于自动填充播放列表。</summary>
    public static List<string> Siblings(string file)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(file));
        if (dir == null || !Directory.Exists(dir)) return [];
        var kind = Audio.Contains(Ext(file)) ? Audio : Video;
        try
        {
            return Directory.EnumerateFiles(dir).Where(f => kind.Contains(Ext(f)) && !Path.GetFileName(f).StartsWith("._"))
                .Order(Comparer<string>.Create(NaturalCompare)).Take(2000).ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }
}
