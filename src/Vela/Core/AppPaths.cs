namespace Vela.Core;

public static class AppPaths
{
    public static string Root { get; } = Init();
    static string Init()
    {
        var env = Environment.GetEnvironmentVariable("VELA_HOME");
        var portable = Path.Combine(AppContext.BaseDirectory, "portable_config");
        var dir = !string.IsNullOrEmpty(env) ? env
            : Directory.Exists(portable) ? portable
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vela");
        Directory.CreateDirectory(dir);
        return dir;
    }
    public static string Settings => Path.Combine(Root, "settings.json");
    public static string History => Path.Combine(Root, "history.json");
    public static string Log => Path.Combine(Root, "vela.log");
    /// <summary>mpv 配置目录：mpv.conf、scripts/、shaders/ 等都放这里。</summary>
    public static string Mpv => Directory.CreateDirectory(Path.Combine(Root, "mpv")).FullName;
    public static string Subtitles => Directory.CreateDirectory(Path.Combine(Root, "subtitles")).FullName;

    /// <summary>先写临时文件再替换，避免中途崩溃损坏数据。</summary>
    public static void WriteAtomic(string path, string text)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, text);
        File.Move(tmp, path, true);
    }
}
