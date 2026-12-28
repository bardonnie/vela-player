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

    const string ProgId = "Vela.Media";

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
        SHChangeNotify(0x08000000, 0, 0, 0);
    }

    /// <summary>打开系统“默认应用”中 Vela 的页面（Windows 11 直接定位，Windows 10 打开总页面）。</summary>
    [SupportedOSPlatform("windows")]
    public static void OpenDefaultApps() =>
        Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=Vela") { UseShellExecute = true });

    [SupportedOSPlatform("windows")]
    public static void UnregisterFileTypes()
    {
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
