using Avalonia;
using Vela.Core;
using Vela.Platform;

namespace Vela;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject);
        // 供资源管理器缩略图扩展调用，不读设置也不显示界面
        if (args is ["--thumbnail", .. var rest]) { try { return FrameGrabber.Run(rest); } catch (Exception e) { LogCrash(e); return 1; } }
        // 供安装/卸载程序调用，不显示界面
        if (args is ["--register" or "--unregister" or "--set-default"]) return Association(args[0]);
        // 相对路径要在转交给已运行实例之前展开
        args = args.Select(a => !a.StartsWith("--") && !Media.IsUrl(a) && (File.Exists(a) || Directory.Exists(a)) ? Path.GetFullPath(a) : a).ToArray();
        App.Settings = Settings.Load(AppPaths.Settings);
        L.Init(App.Settings.Language);
        if (!File.Exists(AppPaths.Settings)) App.Settings.SubLang = L.DefaultSubLangs;
        if (App.Settings.SingleInstance && !args.Contains("--new-window") && SingleInstance.TrySend(args)) return 0;
        App.Args = args;
        if (Mpv.Native.LoadError() is { } err)
        {
            LogCrash(err);
            Shell.ErrorBox("Vela", L.T("无法加载播放内核 libmpv-2.dll。\n\n请确认文件完整，并已安装显卡驱动（需要其中的 vulkan-1.dll）。\n\n", "Could not load libmpv-2.dll.\n\nCheck that the file is present and that your graphics driver is installed (it provides vulkan-1.dll).\n\n") + err);
            return 1;
        }
        try { return BuildAvaloniaApp().StartWithClassicDesktopLifetime([]); }
        catch (Exception e) { LogCrash(e); throw; }
    }

    static int Association(string cmd)
    {
        if (!OperatingSystem.IsWindows()) return 2;
        try
        {
            if (cmd == "--unregister") { Shell.UnregisterFileTypes(); return 0; }
            Shell.RegisterFileTypes();
            if (cmd == "--set-default") Shell.OpenDefaultApps();
            return 0;
        }
        catch (Exception e) { LogCrash(e); return 1; }
    }

    static void LogCrash(object e)
    {
        try { File.AppendAllText(AppPaths.Log, $"{DateTime.Now:s} {e}\n"); } catch (IOException) { }
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect()
        .With(new MacOSPlatformOptions { DisableDefaultApplicationMenuItems = true })
        .With(new AvaloniaNativePlatformOptions { RenderingMode = [AvaloniaNativeRenderingMode.OpenGl] });
}
