using System.Runtime.InteropServices;
using Vela.Mpv;

namespace Vela.Core;

public sealed record Thumbnail(double Time, int Width, int Height, byte[] Bgra);

/// <summary>用独立的 mpv 实例 + 软件渲染按需生成进度条缩略图。所有 mpv 调用都在自己的工作线程上。</summary>
public sealed unsafe class Thumbnailer : IDisposable
{
    const int TargetWidth = 240;
    readonly AutoResetEvent _wake = new(false), _frame = new(false);
    readonly object _lock = new();
    readonly Dictionary<int, Thumbnail> _cache = [];
    readonly Thread _thread;
    string _file = ""; double _time = -1; bool _stop; double _duration;
    /// <summary>在工作线程上触发。</summary>
    public event Action<Thumbnail>? Ready;

    public Thumbnailer()
    {
        _thread = new Thread(Work) { IsBackground = true, Name = "thumbnailer", Priority = ThreadPriority.BelowNormal };
        _thread.Start();
    }

    public void SetFile(string file, double duration)
    {
        lock (_lock) { if (_file != file) { _file = file; _cache.Clear(); _time = -1; } _duration = duration; }
    }

    // 每 1% 最多一张，短视频按 1 秒一张
    double Step => Math.Max(1, _duration / 200);

    public Thumbnail? Request(double time)
    {
        lock (_lock)
        {
            if (_file == "") return null;
            var slot = (int)(time / Step);
            if (_cache.TryGetValue(slot, out var t)) return t;
            _time = slot * Step;
        }
        _wake.Set();
        return null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    static void OnUpdate(nint d) => (GCHandle.FromIntPtr(d).Target as Thumbnailer)?._frame.Set();

    void Work()
    {
        MpvClient? m = null; nint ctx = 0; string loaded = ""; GCHandle self = default;
        using var restarted = new AutoResetEvent(false);
        try
        {
            while (true)
            {
                _wake.WaitOne();
                while (true)
                {
                    string file; double time; double step;
                    lock (_lock)
                    {
                        if (_stop) return;
                        if (_time < 0 || _file == "") break;
                        file = _file; time = _time; _time = -1; step = Step;
                    }
                    if (m == null)
                    {
                        m = new MpvClient();
                        foreach (var (k, v) in new[] { ("vo", "libmpv"), ("aid", "no"), ("sid", "no"), ("audio", "no"), ("pause", "yes"), ("idle", "yes"), ("keep-open", "yes"),
                            ("hr-seek", "no"), ("hwdec", "no"), ("config", "no"), ("terminal", "no"), ("load-scripts", "no"), ("ytdl", "no"), ("osd-level", "0"), ("vd-lavc-threads", "2"),
                            ("demuxer-max-bytes", "4MiB"), ("demuxer-readahead-secs", "0"), ("vd-lavc-skiploopfilter", "all"), ("sws-scaler", "fast-bilinear") })
                            m.Option(k, v);
                        m.DisableBuiltinScripts();
                        m.PlaybackRestart += () => restarted.Set();
                        m.Initialize("no");
                        nint api = Marshal.StringToCoTaskMemUTF8("sw");
                        int e = CreateContext(m, api, out var c);
                        Marshal.FreeCoTaskMem(api);
                        if (e < 0) return;
                        ctx = c;
                        self = GCHandle.Alloc(this);
                        Native.mpv_render_context_set_update_callback(ctx, &OnUpdate, GCHandle.ToIntPtr(self));
                    }
                    restarted.Reset();
                    if (loaded != file) { m.CommandSync("loadfile", file); loaded = file; if (!Pump(restarted, ctx, 4000)) { loaded = ""; continue; } restarted.Reset(); }
                    m.CommandSync("seek", time.ToString(System.Globalization.CultureInfo.InvariantCulture), "absolute+keyframes");
                    if (!Pump(restarted, ctx, 3000)) continue;
                    if (Render(m, ctx, time) is not { } t) continue;
                    lock (_lock) { if (_file != file) continue; _cache[(int)Math.Round(time / step)] = t; }
                    Ready?.Invoke(t);
                }
            }
        }
        catch (Exception e) { Console.Error.WriteLine("thumbnailer: " + e.Message); }
        finally
        {
            if (ctx != 0) Native.mpv_render_context_free(ctx);
            if (self.IsAllocated) self.Free();
            m?.Dispose();
        }
    }

    /// <summary>软件渲染不处理旋转信息（手机竖拍视频），这里按顺时针角度转正。</summary>
    internal static Thumbnail Rotate(Thumbnail t, int degrees)
    {
        degrees = (degrees % 360 + 360) % 360;
        if (degrees is not (90 or 180 or 270)) return t;
        int w = t.Width, h = t.Height, nw = degrees == 180 ? w : h, nh = degrees == 180 ? h : w;
        var o = new byte[t.Bgra.Length];
        var src = MemoryMarshal.Cast<byte, int>(t.Bgra); var dst = MemoryMarshal.Cast<byte, int>(o.AsSpan());
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (nx, ny) = degrees switch { 90 => (h - 1 - y, x), 180 => (w - 1 - x, h - 1 - y), _ => (y, w - 1 - x) };
                dst[ny * nw + nx] = src[y * w + x];
            }
        return new Thumbnail(t.Time, nw, nh, o);
    }

    internal static int CreateContext(MpvClient m, nint api, out nint ctx)
    {
        var p = stackalloc RenderParam[] { new(1, api), new(0, 0) };
        nint c = 0; int e = Native.mpv_render_context_create(&c, m.Handle, p);
        ctx = c; return e;
    }

    /// <summary>等待跳转完成；期间需要不断取走帧，否则 mpv 会等渲染端。</summary>
    bool Pump(AutoResetEvent done, nint ctx, int timeout)
    {
        var end = Environment.TickCount64 + timeout;
        while (Environment.TickCount64 < end && !_stop)
        {
            if (WaitHandle.WaitAny([done, _frame], 100) == 0) return true;
            Native.mpv_render_context_update(ctx);
        }
        return false;
    }

    static Thumbnail? Render(MpvClient m, nint ctx, double time)
    {
        double vw = m.GetDouble("dwidth"), vh = m.GetDouble("dheight");
        if (vw <= 0 || vh <= 0) return null;
        int w = TargetWidth, h = Math.Clamp((int)Math.Round(w * vh / vw), 16, 320);
        if (h == 320) w = Math.Max(16, (int)(h * vw / vh));
        return Render(m, ctx, time, w, h);
    }

    internal static Thumbnail? Render(MpvClient m, nint ctx, double time, int w, int h)
    {
        int stride = (w * 4 + 63) & ~63;
        var mem = (byte*)NativeMemory.AlignedAlloc((nuint)(stride * h), 64);
        nint fmt = Marshal.StringToCoTaskMemUTF8("bgr0");
        try
        {
            Native.mpv_render_context_update(ctx);
            int* size = stackalloc int[] { w, h };
            nuint st = (nuint)stride; int block = 0;
            var p = stackalloc RenderParam[] { new(17, (nint)size), new(18, fmt), new(19, (nint)(&st)), new(20, (nint)mem), new(12, (nint)(&block)), new(0, 0) };
            if (Native.mpv_render_context_render(ctx, p) < 0) return null;
            var buf = new byte[w * 4 * h];
            for (int y = 0; y < h; y++) new ReadOnlySpan<byte>(mem + y * stride, w * 4).CopyTo(buf.AsSpan(y * w * 4));
            for (int i = 3; i < buf.Length; i += 4) buf[i] = 255;
            return Rotate(new Thumbnail(time, w, h, buf), (int)m.GetDouble("video-params/rotate"));
        }
        finally { NativeMemory.AlignedFree(mem); Marshal.FreeCoTaskMem(fmt); }
    }

    public void Dispose()
    {
        lock (_lock) _stop = true;
        _wake.Set(); _frame.Set();
        _thread.Join(3000);
    }
}
