using System.Net;
using System.Text;
using Vela.Core;
using Vela.Views;
using Xunit;

namespace Vela.Tests;

public class UnitTests
{
    static string Tmp() => Directory.CreateTempSubdirectory("vela").FullName;

    [Theory]
    [InlineData("1:02:03", 3723)] [InlineData("62:03", 3723)] [InlineData("90", 90)] [InlineData("1：30", 90)] [InlineData("50%", -0.5)]
    public void ParsesTime(string s, double want) => Assert.Equal(want, Media.ParseTime(s));

    [Theory] [InlineData("abc")] [InlineData("1:2:3:4")] [InlineData("-5")] [InlineData("120%")] [InlineData("")]
    public void RejectsBadTime(string s) => Assert.Null(Media.ParseTime(s));

    [Fact] public void FormatsTime() { Assert.Equal("00:05", Media.Time(5)); Assert.Equal("1:00:00", Media.Time(3600)); Assert.Equal("-01:30", Media.Time(-90)); Assert.Equal("00:00", Media.Time(double.NaN)); }

    [Fact]
    public void SiblingsUseNaturalOrderAndSameKind()
    {
        var d = Tmp();
        foreach (var n in new[] { "ep10.mkv", "ep2.mkv", "ep1.mkv", "a.mp3", "ep1.srt", "._ep1.mkv" }) File.WriteAllText(Path.Combine(d, n), "");
        Assert.Equal(["ep1.mkv", "ep2.mkv", "ep10.mkv"], Media.Siblings(Path.Combine(d, "ep2.mkv")).Select(Path.GetFileName));
    }

    [Theory] [InlineData("shift+ctrl+a", "Ctrl+Shift+A")] [InlineData("Ctrl++", "Ctrl++")] [InlineData("+", "+")] [InlineData("cmd+Left", "Win+Left")]
    public void NormalizesKeys(string a, string b) => Assert.Equal(b, Shortcuts.Normalize(a));

    [Fact]
    public void DefaultShortcutsAreUniqueAndReachable()
    {
        var l = Shortcuts.Defaults();
        Assert.Empty(l.GroupBy(b => Shortcuts.Normalize(b.Key).ToUpperInvariant()).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Equal("@fullscreen", Shortcuts.Find(l, "f"));
        Assert.Equal("Ctrl+Shift+S", MainWindow.KeyName(Avalonia.Input.Key.S, Avalonia.Input.KeyModifiers.Control | Avalonia.Input.KeyModifiers.Shift));
        Assert.Equal("Enter", MainWindow.KeyName(Avalonia.Input.Key.Enter, 0)); Assert.Equal("PageDown", MainWindow.KeyName(Avalonia.Input.Key.PageDown, 0)); Assert.Equal("PageUp", MainWindow.KeyName(Avalonia.Input.Key.PageUp, 0));
    }

    [Fact]
    public void SettingsRoundTripAndSurviveCorruption()
    {
        var f = Path.Combine(Tmp(), "s.json");
        var s = Settings.Load(f); s.SubFont = "微软雅黑"; s.Volume = 55; s.Save();
        var t = Settings.Load(f); Assert.Equal("微软雅黑", t.SubFont); Assert.Equal(55, t.Volume);
        File.WriteAllText(f, "{oops"); Assert.Equal(80, Settings.Load(f).Volume); Assert.True(File.Exists(f + ".broken"));
    }

    [Fact]
    public void HistoryResumesOnlyInTheMiddle()
    {
        var f = Path.Combine(Tmp(), "h.json"); var h = new History(f);
        h.Record("/a", "A", 1000, 300); h.Record("/b", "B", 1000, 5); h.Record("/c", "C", 1000, 990); h.Record("/d", "D", 30, 15);
        h = new History(f);
        Assert.Equal(300, h.ResumePosition("/a")); Assert.Equal(0, h.ResumePosition("/b")); Assert.Equal(0, h.ResumePosition("/c")); Assert.Equal(0, h.ResumePosition("/d"));
        h.Remove(["/a"]); Assert.Equal(3, new History(f).All().Count);
    }

    [Fact] public void CropIsCentered() { Assert.Equal("960x720+160+0", QuickPanel.Crop(1280, 720, 4 / 3.0)); Assert.Equal("1920x816+0+132", QuickPanel.Crop(1920, 1080, 2.35)); }

    [Fact]
    public void ComputesOpenSubtitlesHash()
    {
        var f = Path.Combine(Tmp(), "x"); File.WriteAllBytes(f, new byte[200000]);
        Assert.Equal(200000.ToString("x16"), OnlineSubtitles.Hash(f));
        File.WriteAllBytes(f, new byte[100]); Assert.Null(OnlineSubtitles.Hash(f));
    }

    sealed class Fake(Func<HttpRequestMessage, string> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(f(r), Encoding.UTF8, "application/json") });
    }

    [Fact]
    public async Task SearchesAndDownloadsSubtitlesSafely()
    {
        var s = new Settings { OpenSubtitlesKey = "k" }; var seen = new List<string>();
        var c = new HttpClient(new Fake(r =>
        {
            seen.Add(r.RequestUri!.ToString());
            if (r.RequestUri.AbsolutePath.EndsWith("/subtitles")) { Assert.Equal("k", r.Headers.GetValues("Api-Key").Single()); return """{"data":[{"attributes":{"language":"en","release":"Rel","download_count":3,"files":[{"file_id":42,"file_name":"x.srt"}]}}]}"""; }
            if (r.RequestUri.AbsolutePath.EndsWith("/download")) return """{"link":"https://dl.example/x","file_name":"../../evil.srt"}""";
            return "subtitle";
        }));
        var o = new OnlineSubtitles(s, c); var (res, err) = await o.Search("My Film", "00ff", "en");
        Assert.Empty(err); Assert.Equal("42", res.Single().Id); Assert.Contains("moviehash=00ff", seen[0]);
        var p = await o.Download(res[0]);
        Assert.Equal(AppPaths.Subtitles, Path.GetDirectoryName(p)); Assert.Equal("evil.srt", Path.GetFileName(p));
    }
}
