using System.Net;
using System.Security.Cryptography;
using Vela.Core;
using Xunit;

namespace Vela.Tests;

public sealed class UpdaterTests
{
    sealed class Fake(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(f(r));
    }
    const string Good = "https://github.com/bardonnie/vela-player/releases/download/v9.1.0/VelaSetup-9.1.0.exe";
    static string Json(string url = Good, string name = "VelaSetup-9.1.0.exe", string digest = "", string extra = "", long size = 5) =>
        $$"""{"tag_name":"v9.1.0","body":"新功能\r\n\r\nSHA-256 (x)","draft":false{{extra}},"assets":[{"name":"{{name}}","size":{{size}},"digest":"{{digest}}","browser_download_url":"{{url}}"}]}""";
    static readonly byte[] Data = [1, 2, 3, 4, 5];
    static string Sha => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Data));
    static string Temp() => Directory.CreateTempSubdirectory("velaupd").FullName;

    [Fact]
    public void ParsesReleaseAndIgnoresUntrustedAssets()
    {
        var u = Updater.Parse(Json(digest: Sha))!;
        Assert.Equal((new Version(9, 1, 0), "新功能", true), (u.Version, u.Notes, u.CanInstall));
        Assert.True(u.Version > Updater.Current);
        Assert.False(Updater.Parse(Json(digest: Sha, url: "https://evil.example/VelaSetup-9.1.0.exe"))!.CanInstall);
        Assert.False(Updater.Parse(Json(digest: Sha, name: "other.exe"))!.CanInstall);
        Assert.False(Updater.Parse(Json())!.CanInstall); // 没有摘要就不能自动安装
        Assert.Null(Updater.Parse(Json(extra: ",\"prerelease\":true")));
        Assert.True(new Version(1, 10, 0) > new Version(1, 9, 0));
    }

    [Fact]
    public async Task DownloadsAndVerifies()
    {
        using var http = new HttpClient(new Fake(r => new(HttpStatusCode.OK) { Content = r.RequestUri!.Host == "api.github.com" ? new StringContent(Json(digest: Sha)) : new ByteArrayContent(Data) }));
        var up = new Updater(http); var u = await up.Latest(); var dir = Temp(); double p = 0;
        var f = await up.Download(u!, v => p = v, default, dir);
        Assert.Equal(Data, File.ReadAllBytes(f)); Assert.Equal(1, p); Assert.Single(Directory.GetFiles(dir));
        Directory.Delete(dir, true);
    }

    [Theory]
    [InlineData(new byte[] { 1, 2, 3, 4, 6 }), InlineData(new byte[] { 1, 2 }), InlineData(new byte[] { 1, 2, 3, 4, 5, 6 })]
    public async Task RejectsTamperedOrTruncatedDownload(byte[] body)
    {
        using var http = new HttpClient(new Fake(_ => new(HttpStatusCode.OK) { Content = new ByteArrayContent(body) })); var dir = Temp();
        await Assert.ThrowsAsync<InvalidDataException>(() => new Updater(http).Download(Updater.Parse(Json(digest: Sha))!, _ => { }, default, dir));
        Assert.Empty(Directory.GetFiles(dir)); Directory.Delete(dir, true);
    }

    [Fact]
    public async Task MissingReleaseIsNotAnError()
    {
        using var http = new HttpClient(new Fake(_ => new(HttpStatusCode.NotFound)));
        Assert.Null(await new Updater(http).Latest());
    }
}
