using System.Globalization;

namespace Vela.Core;

/// <summary>极简双语文案：L.T("中文", "English")。</summary>
public static class L
{
    public static bool Zh { get; private set; } = true;
    public static void Init(string lang) => Zh = lang switch
    {
        "zh" => true,
        "en" => false,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh",
    };
    public static string T(string zh, string en) => Zh ? zh : en;
}
