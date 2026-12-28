using System.Globalization;
using System.Runtime.InteropServices;

namespace Vela.Mpv;

/// <summary>libmpv 客户端句柄的轻量封装。所有事件都在 mpv 事件线程上触发。</summary>
public sealed unsafe class MpvClient : IDisposable
{
    nint _h;
    Thread? _thread;
    volatile bool _closing;

    public nint Handle => _h;
    public event Action<string, object?>? PropertyChanged;
    public event Action? StartFile, FileLoaded, Seeking, PlaybackRestart;
    /// <summary>参数：结束原因 (0=EOF 2=停止 3=退出 4=错误 5=重定向)，错误文本。</summary>
    public event Action<int, string>? EndFile;
    public event Action<string, string, string>? Log;
    /// <summary>文件打开前的同步钩子，可在这里设置 file-local-options。</summary>
    public Action? OnLoadHook;

    public MpvClient()
    {
        _h = Native.mpv_create();
        if (_h == 0) throw new InvalidOperationException("mpv_create failed");
    }

    public bool Option(string name, string value) => Native.mpv_set_option_string(_h, name, value) >= 0;

    /// <summary>关闭 mpv 自带的界面类 Lua 脚本；界面由本程序提供，不需要它们。</summary>
    public void DisableBuiltinScripts()
    {
        foreach (var n in new[] { "stats-overlay", "console", "auto-profiles", "select", "positioning", "commands", "context-menu" }) Option("load-" + n, "no");
    }

    public void Initialize(string logLevel = "warn")
    {
        int e = Native.mpv_initialize(_h);
        if (e < 0) throw new InvalidOperationException("mpv_initialize: " + Native.Error(e));
        Native.mpv_request_log_messages(_h, logLevel);
        if (OnLoadHook != null) Native.mpv_hook_add(_h, 0, "on_load", 0);
        _thread = new Thread(EventLoop) { IsBackground = true, Name = "mpv-events" };
        _thread.Start();
    }

    public void Observe(string name, MpvFormat fmt) => Native.mpv_observe_property(_h, 0, name, fmt);

    public string? Get(string name)
    {
        if (_h == 0) return null;
        nint p = Native.mpv_get_property_string(_h, name);
        if (p == 0) return null;
        var s = Native.Str(p);
        Native.mpv_free(p);
        return s;
    }

    public double GetDouble(string name, double fallback = 0)
    {
        double d;
        return _h != 0 && Native.mpv_get_property(_h, name, MpvFormat.Double, &d) >= 0 ? d : fallback;
    }

    public object? GetNode(string name)
    {
        MpvNode n;
        if (_h == 0 || Native.mpv_get_property(_h, name, MpvFormat.Node, &n) < 0) return null;
        try { return Native.ToObject(n); } finally { Native.mpv_free_node_contents(&n); }
    }

    /// <summary>异步写属性，不会阻塞 UI/渲染线程。</summary>
    public void Set(string name, string value)
    {
        if (_h == 0) return;
        nint s = Marshal.StringToCoTaskMemUTF8(value);
        try { Native.mpv_set_property_async(_h, 0, name, MpvFormat.String, &s); }
        finally { Marshal.FreeCoTaskMem(s); }
    }
    public void Set(string name, double v) => Set(name, v.ToString("0.######", CultureInfo.InvariantCulture));
    public void Set(string name, bool v) => Set(name, v ? "yes" : "no");

    public string? SetSync(string name, string value)
    {
        int e = Native.mpv_set_property_string(_h, name, value);
        return e < 0 ? Native.Error(e) : null;
    }

    public void Command(params string[] args) => Run(args, true);
    /// <summary>同步执行命令，失败时返回错误文本。</summary>
    public string? CommandSync(params string[] args) { int e = Run(args, false); return e < 0 ? Native.Error(e) : null; }
    public string? CommandString(string cmd)
    {
        if (_h == 0) return "closed";
        int e = Native.mpv_command_string(_h, cmd);
        return e < 0 ? Native.Error(e) : null;
    }

    int Run(string[] args, bool async)
    {
        if (_h == 0) return -1;
        nint* a = stackalloc nint[args.Length + 1];
        for (int i = 0; i < args.Length; i++) a[i] = Marshal.StringToCoTaskMemUTF8(args[i]);
        a[args.Length] = 0;
        try { return async ? Native.mpv_command_async(_h, 0, a) : Native.mpv_command(_h, a); }
        finally { for (int i = 0; i < args.Length; i++) Marshal.FreeCoTaskMem(a[i]); }
    }

    void EventLoop()
    {
        while (!_closing)
        {
            var ev = Native.mpv_wait_event(_h, -1);
            try
            {
                switch (ev->Id)
                {
                    case MpvEventId.Shutdown: return;
                    case MpvEventId.StartFile: StartFile?.Invoke(); break;
                    case MpvEventId.FileLoaded: FileLoaded?.Invoke(); break;
                    case MpvEventId.Seek: Seeking?.Invoke(); break;
                    case MpvEventId.PlaybackRestart: PlaybackRestart?.Invoke(); break;
                    case MpvEventId.EndFile:
                        var ef = (MpvEventEndFile*)ev->Data;
                        EndFile?.Invoke(ef->Reason, ef->Reason == 4 ? Native.Error(ef->Error) : "");
                        break;
                    case MpvEventId.LogMessage:
                        var lm = (MpvEventLog*)ev->Data;
                        Log?.Invoke(Native.Str(lm->Prefix), Native.Str(lm->Level), Native.Str(lm->Text).TrimEnd());
                        break;
                    case MpvEventId.PropertyChange:
                        var p = (MpvEventProperty*)ev->Data;
                        PropertyChanged?.Invoke(Native.Str(p->Name), Convert(p->Format, p->Data));
                        break;
                    case MpvEventId.Hook:
                        try { OnLoadHook?.Invoke(); }
                        finally { Native.mpv_hook_continue(_h, ((MpvEventHook*)ev->Data)->Id); }
                        break;
                }
            }
            catch (Exception e) { Console.Error.WriteLine("mpv event handler: " + e); }
        }
    }

    static object? Convert(MpvFormat f, nint d) => d == 0 ? null : f switch
    {
        MpvFormat.Flag => *(int*)d != 0,
        MpvFormat.Int64 => *(long*)d,
        MpvFormat.Double => *(double*)d,
        MpvFormat.String or MpvFormat.OsdString => Native.Str(*(nint*)d),
        MpvFormat.Node => Native.ToObject(*(MpvNode*)d),
        _ => null,
    };

    /// <summary>销毁句柄。渲染上下文必须先释放。</summary>
    public void Dispose()
    {
        if (_h == 0) return;
        _closing = true;
        Native.mpv_wakeup(_h);
        if (_thread != null && _thread != Thread.CurrentThread) _thread.Join(3000);
        var h = _h; _h = 0;
        Native.mpv_terminate_destroy(h);
    }
}
