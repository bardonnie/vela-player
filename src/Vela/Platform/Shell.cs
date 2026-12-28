using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using Vela.Core;

namespace Vela.Platform;

public static partial class Shell
{
    [LibraryImport("kernel32.dll")] private static partial uint SetThreadExecutionState(uint f);
    [LibraryImport("shell32.dll")] private static partial void SHChangeNotify(int e, uint f, nint a, nint b);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int MessageBoxW(nint h, string text, string title, uint type);

    public static void ErrorBox(string title, string text)
    {
        if (OperatingSystem.IsWindows()) _ = MessageBoxW(0, text, title, 0x10); else Console.Error.WriteLine(text);
    }

    /// <summary>播放时阻止系统休眠和熄屏。必须始终在同一线程调用。</summary>
    public static void KeepAwake(bool on, bool display)
    {
        if (!OperatingSystem.IsWindows()) return;
        _ = SetThreadExecutionState(0x80000000u | (on ? 1u : 0) | (on && display ? 2u : 0));
    }

    public static void Reveal(string path)
    {
        if (Directory.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else if (File.Exists(path))
        {
            if (OperatingSystem.IsWindows()) Process.Start("explorer.exe", $"/select,\"{path}\"");
            else if (OperatingSystem.IsMacOS()) Process.Start("open", ["-R", path]);
        }
    }

    /// <summary>由安装程序装的才能自动更新；开发版和旧绿色版只引导去下载页面。</summary>
    public static bool IsInstalled => OperatingSystem.IsWindows() && File.Exists(Path.Combine(AppContext.BaseDirectory, "Uninstall.exe"));

    public static void OpenWeb(string url) { using var _ = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }

    const string ProgId = "Vela.Media";
    // 缩略图扩展 VelaThumb.dll，CLSID 与 shellext/VelaThumb.cpp 一致
    const string ThumbClsid = "{ADE2D3D5-C8FA-41C1-B152-35105F2A48D3}";
    const string ThumbHandler = @"ShellEx\{E357FCCD-A995-4576-B01F-234630154E96}";
    const string ThumbBackup = @"Software\Vela\ThumbnailBackup";

    /// <summary>在当前用户下登记为可选播放器。Windows 10+ 不允许程序静默改默认项，需用户在系统设置里确认。</summary>
    [SupportedOSPlatform("windows")]
    public static void RegisterFileTypes()
    {
        var exe = Environment.ProcessPath!;
        using (var k = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
        {
            k.SetValue("", "Vela Media File");
            using var i = k.CreateSubKey("DefaultIcon"); i.SetValue("", $"\"{exe}\",0");
            using var c = k.CreateSubKey(@"shell\open\command"); c.SetValue("", $"\"{exe}\" \"%1\"");
        }
        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Vela\Capabilities"))
        {
            k.SetValue("ApplicationName", "Vela"); k.SetValue("ApplicationDescription", "Vela media player");
            using var a = k.CreateSubKey("FileAssociations");
            foreach (var e in Media.Video.Concat(Media.Audio)) a.SetValue("." + e, ProgId);
        }
        foreach (var e in Media.Video.Concat(Media.Audio))
        {
            using var o = Registry.CurrentUser.CreateSubKey($@"Software\Classes\.{e}\OpenWithProgids");
            o.SetValue(ProgId, "");
        }
        using (var r = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications")) r.SetValue("Vela", @"Software\Vela\Capabilities");
        RegisterThumbnails(Path.Combine(AppContext.BaseDirectory, "VelaThumb.dll"));
        SHChangeNotify(0x08000000, 0, 0, 0);
    }

    /// <summary>让资源管理器为视频文件显示画面。写在扩展名下，因此换用别的默认播放器也有效；音频仍用系统的专辑封面。</summary>
    [SupportedOSPlatform("windows")]
    static void RegisterThumbnails(string dll)
    {
        if (!File.Exists(dll)) return;
        using (var k = Registry.CurrentUser.CreateSubKey($@"Software\Classes\CLSID\{ThumbClsid}"))
        {
            k.SetValue("", "Vela Thumbnail Provider");
            // 需要文件路径（IInitializeWithFile）；解码在单独的 Vela.exe 进程里进行
            k.SetValue("DisableProcessIsolation", 1, RegistryValueKind.DWord);
            using var s = k.CreateSubKey("InprocServer32"); s.SetValue("", dll); s.SetValue("ThreadingModel", "Apartment");
        }
        using var backup = Registry.CurrentUser.CreateSubKey(ThumbBackup);
        foreach (var e in Media.Video)
        {
            using var k = Registry.CurrentUser.CreateSubKey($@"Software\Classes\.{e}\{ThumbHandler}");
            // 当前用户下已有其他软件的扩展时记下来，取消登记时还原
            if (k.GetValue("") is string old && old != "" && !old.Equals(ThumbClsid, StringComparison.OrdinalIgnoreCase)) backup.SetValue(e, old);
            k.SetValue("", ThumbClsid);
        }
    }

    [SupportedOSPlatform("windows")]
    static void UnregisterThumbnails()
    {
        using (var backup = Registry.CurrentUser.OpenSubKey(ThumbBackup))
            foreach (var e in Media.Video)
            {
                var path = $@"Software\Classes\.{e}\{ThumbHandler}";
                using (var k = Registry.CurrentUser.OpenSubKey(path, true))
                {
                    if (k?.GetValue("") is not string cur || !cur.Equals(ThumbClsid, StringComparison.OrdinalIgnoreCase)) continue;
                    if (backup?.GetValue(e) is string old) { k.SetValue("", old); continue; }
                }
                Registry.CurrentUser.DeleteSubKeyTree(path, false);
            }
        Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\CLSID\{ThumbClsid}", false);
    }

    /// <summary>打开系统“默认应用”中 Vela 的页面（Windows 11 直接定位，Windows 10 打开总页面）。</summary>
    [SupportedOSPlatform("windows")]
    public static void OpenDefaultApps() =>
        Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=Vela") { UseShellExecute = true });

    [SupportedOSPlatform("windows")]
    public static void UnregisterFileTypes()
    {
        UnregisterThumbnails(); // 要在删除 Software\Vela 之前，备份在里面
        Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Vela", false);
        foreach (var e in Media.Video.Concat(Media.Audio))
        {
            using var o = Registry.CurrentUser.OpenSubKey($@"Software\Classes\.{e}\OpenWithProgids", true);
            o?.DeleteValue(ProgId, false);
        }
        using (var r = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true)) r?.DeleteValue("Vela", false);
        SHChangeNotify(0x08000000, 0, 0, 0);
    }
}
