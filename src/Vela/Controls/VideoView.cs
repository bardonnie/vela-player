using System.Runtime.InteropServices;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Threading;
using Vela.Mpv;

namespace Vela.Controls;

/// <summary>通过 mpv render API 把视频画进 Avalonia 的 OpenGL 表面（Windows 上为 ANGLE/D3D11），因此界面可以直接叠加在视频上。</summary>
public sealed unsafe class VideoView : OpenGlControlBase
{
    MpvClient? _mpv;
    nint _ctx;
    GCHandle _self;
    GlInterface? _gl;
    int _queued;

    /// <summary>渲染上下文就绪后触发；在此之前不要加载文件，否则 mpv 会因没有视频输出而关闭视频轨。</summary>
    public event Action? RenderReady;
    public event Action<string>? RenderFailed;
    public long FramesRendered { get; private set; }

    public void Attach(MpvClient mpv) => _mpv = mpv;

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    static nint GetProc(nint ctx, nint name) =>
        (GCHandle.FromIntPtr(ctx).Target as VideoView)?._gl is { } gl ? gl.GetProcAddress(Native.Str(name)) : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    static void OnUpdate(nint ctx)
    {
        if (GCHandle.FromIntPtr(ctx).Target is VideoView v && Interlocked.Exchange(ref v._queued, 1) == 0)
            Dispatcher.UIThread.Post(v.Tick, DispatcherPriority.Render);
    }

    void Tick()
    {
        Interlocked.Exchange(ref _queued, 0);
        if (_ctx != 0 && (Native.mpv_render_context_update(_ctx) & 1) != 0) RequestNextFrameRendering();
    }

    protected override void OnOpenGlInit(GlInterface gl)
    {
        if (_mpv == null || _mpv.Handle == 0) return;
        _gl = gl;
        _self = GCHandle.Alloc(this);
        nint api = Marshal.StringToCoTaskMemUTF8("opengl");
        var init = new GlInitParams { GetProcAddress = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint>)&GetProc, Ctx = GCHandle.ToIntPtr(_self) };
        var p = stackalloc RenderParam[] { new(1, api), new(2, (nint)(&init)), new(0, 0) };
        nint c;
        int e = Native.mpv_render_context_create(&c, _mpv.Handle, p);
        Marshal.FreeCoTaskMem(api);
        if (e < 0) { _self.Free(); var msg = Native.Error(e); Dispatcher.UIThread.Post(() => RenderFailed?.Invoke(msg)); return; }
        _ctx = c;
        Native.mpv_render_context_set_update_callback(_ctx, &OnUpdate, GCHandle.ToIntPtr(_self));
        Dispatcher.UIThread.Post(() => RenderReady?.Invoke());
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (_ctx == 0) return;
        var scale = Avalonia.Controls.TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        var fbo = new GlFbo { Fbo = fb, W = Math.Max(1, (int)(Bounds.Width * scale)), H = Math.Max(1, (int)(Bounds.Height * scale)) };
        int flip = 1, block = 0;
        var p = stackalloc RenderParam[] { new(3, (nint)(&fbo)), new(4, (nint)(&flip)), new(12, (nint)(&block)), new(0, 0) };
        Native.mpv_render_context_render(_ctx, p);
        FramesRendered++;
    }

    protected override void OnOpenGlDeinit(GlInterface gl) => Release();

    protected override void OnOpenGlLost() { Release(); base.OnOpenGlLost(); }

    void Release()
    {
        if (_ctx == 0) return;
        Native.mpv_render_context_set_update_callback(_ctx, null, 0);
        Native.mpv_render_context_free(_ctx);
        _ctx = 0; _gl = null;
        if (_self.IsAllocated) _self.Free();
    }
}
