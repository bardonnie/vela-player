using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Vela.Core;
using Xunit;

namespace Vela.Tests;

public sealed class LanguageTests
{
    static string Src([CallerFilePath] string me = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(me)!, "../../src/Vela"));
    static readonly Regex Call = new("""L\.[TF]\(\s*"(?:[^"\\]|\\.)*"\s*,\s*("(?:[^"\\]|\\.)*")""");
    static readonly Regex Hole = new(@"\{\d[^}]*\}");

    static HashSet<string> Used() => Directory.EnumerateFiles(Src(), "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && Path.GetFileName(f) != "L.cs")
        .SelectMany(f => Call.Matches(File.ReadAllText(f))).Select(m => JsonSerializer.Deserialize<string>(m.Groups[1].Value)!).ToHashSet();

    public static TheoryData<string> Codes => new(L.Languages.Select(l => l.Code).Where(c => c is not ("zh" or "en")));

    [Theory, MemberData(nameof(Codes))]
    public void EveryStringIsTranslated(string code)
    {
        var map = L.Load(code); var used = Used();
        Assert.True(used.Count > 300);
        Assert.Empty(used.Except(map.Keys)); // 新增文案后要补翻译
        Assert.Empty(map.Keys.Except(used)); // 已不用的条目应删掉
        foreach (var (en, t) in map)
        {
            Assert.False(string.IsNullOrWhiteSpace(t), en);
            Assert.Equal(Hole.Matches(en).Select(m => m.Value).Order(), Hole.Matches(t).Select(m => m.Value).Order());
        }
    }

    [Theory]
    [InlineData("zh-CN", "zh"), InlineData("zh-SG", "zh"), InlineData("zh-TW", "zh-Hant"), InlineData("zh-HK", "zh-Hant"), InlineData("zh-Hant-TW", "zh-Hant")]
    [InlineData("ja-JP", "ja"), InlineData("es-MX", "es"), InlineData("pt-PT", "pt-BR"), InlineData("pt-BR", "pt-BR"), InlineData("en-GB", "en"), InlineData("it-IT", "en")]
    public void MatchesSystemLanguage(string system, string want) => Assert.Equal(want, L.Match(CultureInfo.GetCultureInfo(system)));
}
