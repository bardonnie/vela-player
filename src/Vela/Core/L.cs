using System.Globalization;
using System.Text.Json;

namespace Vela.Core;

/// <summary>
/// 界面文案：L.T("中文", "English")。简体中文和英文直接写在代码里，其他语言以英文原文为键，
/// 从 Lang/&lt;代码&gt;.json 读取，缺少的条目回退到英文。
/// </summary>
public static class L
{
    /// <summary>支持的语言，名称用该语言自己的写法。</summary>
    public static readonly (string Name, string Code)[] Languages =
    [
        ("简体中文", "zh"), ("繁體中文", "zh-Hant"), ("English", "en"), ("日本語", "ja"), ("한국어", "ko"),
        ("Español", "es"), ("Français", "fr"), ("Deutsch", "de"), ("Português (Brasil)", "pt-BR"), ("Русский", "ru"),
    ];

    static Dictionary<string, string> _map = [];
    public static string Code { get; private set; } = "zh";

    public static void Init(string lang)
    {
        Code = Languages.Any(l => l.Code == lang) ? lang : Match(CultureInfo.CurrentUICulture);
        _map = Code is "zh" or "en" ? [] : Load(Code);
        // 影响字体回退：同一个汉字在中日韩字体里写法不同
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(Code == "zh" ? "zh-Hans" : Code);
    }

    /// <summary>为系统语言找最接近的界面语言，没有就用英文。</summary>
    public static string Match(CultureInfo c)
    {
        for (var x = c; x.Name != ""; x = x.Parent)
        {
            if (x.Name is "zh-Hant" or "zh-TW" or "zh-HK" or "zh-MO") return "zh-Hant";
            if (Languages.FirstOrDefault(l => l.Code.Equals(x.Name, StringComparison.OrdinalIgnoreCase)).Code is { } code) return code;
            if (x.Name == "pt") return "pt-BR";
        }
        return "en";
    }

    public static Dictionary<string, string> Load(string code)
    {
        using var s = typeof(L).Assembly.GetManifestResourceStream($"Lang.{code}.json");
        return s == null ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(s)!;
    }

    public static string T(string zh, string en) => Code == "zh" ? zh : _map.GetValueOrDefault(en, en);

    /// <summary>带参数的文案，用 {0} 占位，便于翻译时调整语序。</summary>
    public static string F(string zh, string en, params object[] args) => string.Format(CultureInfo.CurrentCulture, T(zh, en), args);

    /// <summary>首次使用时的首选字幕语言：界面语言在前，英文在后。</summary>
    public static string DefaultSubLangs => Code switch
    {
        "zh" or "zh-Hant" => "zh,chi,zho,en,eng", "ja" => "ja,jpn,en,eng", "ko" => "ko,kor,en,eng", "es" => "es,spa,en,eng", "fr" => "fr,fre,fra,en,eng",
        "de" => "de,ger,deu,en,eng", "pt-BR" => "pt,por,en,eng", "ru" => "ru,rus,en,eng", _ => "en,eng",
    };

    /// <summary>在线查找字幕时的默认语言（OpenSubtitles 的语言代码）。</summary>
    public static string SubtitleSearchLangs => Code switch { "zh" => "zh-cn,zh-tw,en", "zh-Hant" => "zh-tw,zh-cn,en", "pt-BR" => "pt-br,pt-pt,en", "en" => "en", _ => Code + ",en" };
}
