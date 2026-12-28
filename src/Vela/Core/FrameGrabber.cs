using System.Globalization;
using System.Runtime.InteropServices;
using Vela.Mpv;

namespace Vela.Core;

/// <summary>同步取一帧代表画面，供资源管理器缩略图使用（Vela.exe --thumbnail 尺寸 输出 视频）。</summary>
public static unsafe class FrameGrabber
{
    /// <summary>输出格式：'VTH1'、宽、高（均为 int32 小端），随后是自上而下的 BGRA。shellext/VelaThumb.cpp 按此读取。</summary>
    public const int Magic = 0x31485456;

    public static int Run(string[] args)
    {
        if (args.Length != 3 || !int.TryParse(args[0], out var size)) return 2;
        // 遇到异常文件时保证进程会退出
        using var watchdog = new Timer(_ => Environment.Exit(3), null, 14000, Timeout.Infinite);
        if (Grab(args[2], Math.Clamp(size, 16, 2048)) is not { } t) return 1;
        using var w = new BinaryWriter(File.Create(args[1]));
        w.Write(Magic); w.Write(t.Width); w.Write(t.Height); w.Write(t.Bgra);
        return 0;
    }

    public static Thumbnail? Grab(string file, int size)
    {
        using var done = new AutoResetEvent(false);
        var failed = false;
        using var m = new MpvClient();
        foreach (var (k, v) in new[] { ("vo", "libmpv"), ("audio", "no"), ("sid", "no"), ("pause", "yes"), ("idle", "yes"), ("keep-open", "yes"), ("hr-seek", "no"), ("hwdec", "no"),
            ("config", "no"), ("terminal", "no"), ("load-scripts", "no"), ("ytdl", "no"), ("osd-level", "0"), ("vd-lavc-threads", "4"), ("demuxer-max-bytes", "8MiB"), ("demuxer-readahead-secs", "0"),
            // 只是浏览文件夹就会触发取帧，所以只读这个文件本身：不当播放列表解析，不跟随外部引用，不联网
            ("demuxer", "lavf"), ("access-references", "no"), ("ordered-chapters", "no"), ("autoload-files", "no"), ("demuxer-lavf-o", "protocol_whitelist=file") })
            m.Option(k, v);
        m.DisableBuiltinScripts();
        m.PlaybackRestart += () => done.Set();
        m.EndFile += (_, _) => { failed = true; done.Set(); };
        m.Initialize("no");
        nint api = Marshal.StringToCoTaskMemUTF8("sw");
        int e = Thumbnailer.CreateContext(m, api, out var ctx);
        Marshal.FreeCoTaskMem(api);
        if (e < 0) return null;
        try
        {
            bool Wait(int ms)
            {
                for (var end = Environment.TickCount64 + ms; Environment.TickCount64 < end; Native.mpv_render_context_update(ctx))
                    if (done.WaitOne(10)) return !failed;
                return false;
            }
            Thumbnail? Shot()
            {
                double w = m.GetDouble("dwidth"), h = m.GetDouble("dheight");
                if (w <= 0 || h <= 0) return null;
                var k = Math.Min(1, size / Math.Max(w, h));
                return Thumbnailer.Render(m, ctx, 0, Math.Max(1, (int)Math.Round(w * k)), Math.Max(1, (int)Math.Round(h * k)));
            }
            if (m.CommandSync("loadfile", Path.GetFullPath(file)) != null || !Wait(5000)) return null;
            var best = Shot();
            var score = Detail(best);
            var duration = m.GetDouble("duration");
            if (duration < 2) return best;
            // 开头常是黑场或片头；依次尝试几个位置，取到有内容的画面为止
            foreach (var at in new[] { 0.1, 0.25, 0.5 })
            {
                if (m.CommandSync("seek", (duration * at).ToString("0.###", CultureInfo.InvariantCulture), "absolute+keyframes") != null || !Wait(2500)) break;
                var t = Shot(); var s = Detail(t);
                if (t != null && (best == null || s > score || s >= Enough)) { best = t; score = s; }
                if (score >= Enough && t == best) break;
            }
            return best;
        }
        finally { Native.mpv_render_context_free(ctx); }
    }

    const double Enough = 12;

    /// <summary>亮度标准差，用来识别纯黑、纯色画面。</summary>
    internal static double Detail(Thumbnail? t)
    {
        if (t == null) return -1;
        double sum = 0, sq = 0; int n = 0;
        for (int i = 0; i + 3 < t.Bgra.Length; i += 4 * 7, n++)
        {
            double y = 0.114 * t.Bgra[i] + 0.587 * t.Bgra[i + 1] + 0.299 * t.Bgra[i + 2];
            sum += y; sq += y * y;
        }
        return n == 0 ? 0 : Math.Sqrt(Math.Max(0, sq / n - sum / n * (sum / n)));
    }
}
