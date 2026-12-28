using System.Reflection;
using System.Runtime.InteropServices;

namespace Vela.Mpv;

public enum MpvFormat { None = 0, String = 1, OsdString = 2, Flag = 3, Int64 = 4, Double = 5, Node = 6, NodeArray = 7, NodeMap = 8, ByteArray = 9 }

internal enum MpvEventId
{
    None = 0, Shutdown = 1, LogMessage = 2, GetPropertyReply = 3, SetPropertyReply = 4, CommandReply = 5,
    StartFile = 6, EndFile = 7, FileLoaded = 8, Idle = 11, ClientMessage = 16, VideoReconfig = 17,
    AudioReconfig = 18, Seek = 20, PlaybackRestart = 21, PropertyChange = 22, QueueOverflow = 24, Hook = 25,
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEvent { public MpvEventId Id; public int Error; public ulong UserData; public nint Data; }

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventProperty { public nint Name; public MpvFormat Format; public nint Data; }

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventEndFile { public int Reason; public int Error; public long EntryId; public long InsertId; public int InsertCount; }

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventLog { public nint Prefix; public nint Level; public nint Text; public int LogLevel; }

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventHook { public nint Name; public ulong Id; }

[StructLayout(LayoutKind.Explicit, Size = 16)]
internal struct MpvNode
{
    [FieldOffset(0)] public nint Ptr;
    [FieldOffset(0)] public int Flag;
    [FieldOffset(0)] public long Int64;
    [FieldOffset(0)] public double Double;
    [FieldOffset(8)] public MpvFormat Format;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvNodeList { public int Num; public nint Values; public nint Keys; }

[StructLayout(LayoutKind.Sequential)]
internal struct RenderParam
{
    public int Type; public nint Data;
    public RenderParam(int type, nint data) { Type = type; Data = data; }
}

[StructLayout(LayoutKind.Sequential)]
internal struct GlInitParams { public nint GetProcAddress; public nint Ctx; }

[StructLayout(LayoutKind.Sequential)]
internal struct GlFbo { public int Fbo; public int W; public int H; public int InternalFormat; }

internal static unsafe partial class Native
{
    const string Lib = "mpv";

    static Native()
    {
        NativeLibrary.SetDllImportResolver(typeof(Native).Assembly, Resolve);
    }

    static nint Resolve(string name, Assembly asm, DllImportSearchPath? path)
    {
        if (name != Lib) return 0;
        string[] candidates = OperatingSystem.IsWindows()
            ? [Path.Combine(AppContext.BaseDirectory, "libmpv-2.dll"), "libmpv-2.dll", "mpv-2.dll"]
            : OperatingSystem.IsMacOS()
                ? ["/opt/homebrew/lib/libmpv.2.dylib", "/usr/local/lib/libmpv.2.dylib", "libmpv.2.dylib"]
                : ["libmpv.so.2", "libmpv.so"];
        foreach (var c in candidates)
            if (NativeLibrary.TryLoad(c, out var h)) return h;
        throw new DllNotFoundException("libmpv not found: " + string.Join(", ", candidates));
    }

    [LibraryImport(Lib)] public static partial nint mpv_create();
    [LibraryImport(Lib)] public static partial int mpv_initialize(nint h);
    [LibraryImport(Lib)] public static partial void mpv_terminate_destroy(nint h);
    [LibraryImport(Lib)] public static partial nint mpv_error_string(int e);
    [LibraryImport(Lib)] public static partial void mpv_free(nint p);
    [LibraryImport(Lib)] public static partial void mpv_free_node_contents(MpvNode* n);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_set_option_string(nint h, string name, string value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_set_property_string(nint h, string name, string value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_set_property_async(nint h, ulong ud, string name, MpvFormat fmt, void* data);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial nint mpv_get_property_string(nint h, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_get_property(nint h, string name, MpvFormat fmt, void* data);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_observe_property(nint h, ulong ud, string name, MpvFormat fmt);
    [LibraryImport(Lib)] public static partial int mpv_command(nint h, nint* args);
    [LibraryImport(Lib)] public static partial int mpv_command_async(nint h, ulong ud, nint* args);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_command_string(nint h, string cmd);
    [LibraryImport(Lib)] public static partial MpvEvent* mpv_wait_event(nint h, double timeout);
    [LibraryImport(Lib)] public static partial void mpv_wakeup(nint h);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_request_log_messages(nint h, string level);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_hook_add(nint h, ulong ud, string name, int priority);
    [LibraryImport(Lib)] public static partial int mpv_hook_continue(nint h, ulong id);

    [LibraryImport(Lib)] public static partial int mpv_render_context_create(nint* ctx, nint h, RenderParam* p);
    [LibraryImport(Lib)] public static partial void mpv_render_context_set_update_callback(nint ctx, delegate* unmanaged[Cdecl]<nint, void> cb, nint d);
    [LibraryImport(Lib)] public static partial ulong mpv_render_context_update(nint ctx);
    [LibraryImport(Lib)] public static partial int mpv_render_context_render(nint ctx, RenderParam* p);
    [LibraryImport(Lib)] public static partial void mpv_render_context_free(nint ctx);

    /// <summary>试加载 libmpv，失败时返回原因。</summary>
    public static string? LoadError()
    {
        try { mpv_error_string(0); return null; }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException or TypeInitializationException) { return e.Message; }
    }

    public static string Str(nint p) => Marshal.PtrToStringUTF8(p) ?? "";
    public static string Error(int e) => Str(mpv_error_string(e));

    /// <summary>把 mpv_node 转成普通 .NET 对象 (Dictionary / List / string / bool / long / double)。</summary>
    public static object? ToObject(in MpvNode n)
    {
        switch (n.Format)
        {
            case MpvFormat.String: return Str(n.Ptr);
            case MpvFormat.Flag: return n.Flag != 0;
            case MpvFormat.Int64: return n.Int64;
            case MpvFormat.Double: return n.Double;
            case MpvFormat.NodeArray:
            {
                var l = (MpvNodeList*)n.Ptr;
                var r = new List<object?>(l->Num);
                for (int i = 0; i < l->Num; i++) r.Add(ToObject(((MpvNode*)l->Values)[i]));
                return r;
            }
            case MpvFormat.NodeMap:
            {
                var l = (MpvNodeList*)n.Ptr;
                var r = new Dictionary<string, object?>(l->Num);
                for (int i = 0; i < l->Num; i++) r[Str(((nint*)l->Keys)[i])] = ToObject(((MpvNode*)l->Values)[i]);
                return r;
            }
            default: return null;
        }
    }
}
