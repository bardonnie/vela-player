using System.Diagnostics;
using System.Runtime.CompilerServices;
using Vela.Core;
using Xunit;

namespace Vela.Tests;

static class Env
{
    [ModuleInitializer]
    public static void Init() => Environment.SetEnvironmentVariable("VELA_HOME", Directory.CreateTempSubdirectory("velahome").FullName);
}

/// <summary>用真实 libmpv（空视频/音频输出）跑的集成测试。需要 PATH 中有 ffmpeg 生成样片。</summary>
public sealed class MediaFixture : IDisposable
{
    public readonly string Dir = Directory.CreateTempSubdirectory("velamedia").FullName;
    public string Ep(int n) => Path.Combine(Dir, $"集{n}.mkv");
    public string Song => Path.Combine(Dir, "song.flac");
    public string Srt => Path.Combine(Dir, "外挂.srt");
    public MediaFixture()
    {
        File.WriteAllText(Path.Combine(Dir, "ch.txt"), ";FFMETADATA1\n[CHAPTER]\nTIMEBASE=1/1\nSTART=0\nEND=50\ntitle=One\n[CHAPTER]\nTIMEBASE=1/1\nSTART=50\nEND=100\ntitle=Two\n");
        File.WriteAllText(Srt, "1\n00:00:00,000 --> 00:01:00,000\n你好\n");
        Ff("-f", "lavfi", "-i", "testsrc=s=320x180:r=10:d=100", "-f", "lavfi", "-i", "sine=d=100", "-f", "lavfi", "-i", "sine=880:d=100", "-i", "ch.txt", "-map", "0", "-map", "1", "-map", "2", "-map_metadata", "3", "-c:v", "libx264", "-preset", "ultrafast", "-g", "10", "-c:a", "aac", Ep(1));
        File.Copy(Ep(1), Ep(2)); File.Copy(Ep(1), Ep(10));
        Ff("-f", "lavfi", "-i", "sine=d=20", Song);
    }
    public void Ff(params string[] a)
    {
        var i = new ProcessStartInfo("ffmpeg", ["-v", "error", "-y", .. a]) { WorkingDirectory = Dir }; using var p = Process.Start(i)!; p.WaitForExit(); Assert.Equal(0, p.ExitCode);
    }
    public void Dispose() => Directory.Delete(Dir, true);
}

public sealed class PlayerTests(MediaFixture m) : IClassFixture<MediaFixture>
{
    sealed class Host : IDisposable
    {
        readonly System.Collections.Concurrent.BlockingCollection<Action> _q = [];
        public readonly PlayerCore P; public readonly History H; public readonly List<string> Osd = [];
        public Host(Settings? s = null, History? h = null)
        {
            H = h ?? new History(Path.Combine(Directory.CreateTempSubdirectory("velah").FullName, "h.json"));
            P = new PlayerCore(s ?? new Settings(), H, a => _q.Add(a), c => { c.Option("vo", "null"); c.Option("ao", "null"); c.Option("hwdec", "no"); /* macOS 的 dotnet 宿主禁止 LuaJIT */ c.Option("ytdl", "no"); });
            P.Osd += (t, _) => Osd.Add(t);
        }
        public void Until(Func<bool> f, string what)
        {
            var end = Environment.TickCount64 + 10000;
            while (!f()) { Assert.True(Environment.TickCount64 < end, "timeout: " + what + "\n" + P.LogText()); if (_q.TryTake(out var a, 20)) a(); }
        }
        public void Dispose() => P.Dispose();
    }

    [Fact]
    public void GrabsRepresentativeFrame()
    {
        var dir = Directory.CreateTempSubdirectory("velathumb").FullName;
        // 开头 40% 是黑场，应跳过它
        var f = Path.Combine(dir, "thumb 预览.mp4");
        m.Ff("-f", "lavfi", "-i", "color=black:s=640x360:r=10:d=8", "-f", "lavfi", "-i", "testsrc=s=640x360:r=10:d=12", "-filter_complex", "concat=n=2:v=1", "-c:v", "libx264", "-preset", "ultrafast", "-g", "10", f);
        var o = Path.Combine(dir, "o.bin");
        Assert.Equal(0, FrameGrabber.Run(["256", o, f]));
        var b = File.ReadAllBytes(o);
        Assert.Equal((FrameGrabber.Magic, 256, 144), (BitConverter.ToInt32(b, 0), BitConverter.ToInt32(b, 4), BitConverter.ToInt32(b, 8)));
        Assert.Equal(12 + 256 * 144 * 4, b.Length);
        Assert.True(FrameGrabber.Detail(new Thumbnail(0, 256, 144, b[12..])) > 30);
        Directory.Delete(dir, true);
    }

    [Theory]
    [InlineData(90), InlineData(180), InlineData(270)]
    public void GrabbedFrameFollowsRotationMetadata(int deg)
    {
        var dir = Directory.CreateTempSubdirectory("velathumb").FullName;
        string a = Path.Combine(dir, "a.mp4"), b = Path.Combine(dir, "b.mp4"), raw = Path.Combine(dir, "ref.raw");
        m.Ff("-f", "lavfi", "-i", "testsrc=s=320x180:r=10:d=1", "-c:v", "libx264", "-preset", "ultrafast", a);
        m.Ff("-display_rotation", deg.ToString(), "-i", a, "-c", "copy", b);
        m.Ff("-i", b, "-frames:v", "1", "-f", "rawvideo", "-pix_fmt", "bgr0", raw); // ffmpeg 会自动转正
        var t = FrameGrabber.Grab(b, 320)!; var want = File.ReadAllBytes(raw);
        Assert.Equal(deg == 180 ? (320, 180) : (180, 320), (t.Width, t.Height));
        double diff = 0; for (int i = 0; i < want.Length; i++) if (i % 4 != 3) diff += Math.Abs(want[i] - t.Bgra[i]);
        Assert.True(diff / want.Length < 8, $"mean diff {diff / want.Length}");
        Directory.Delete(dir, true);
    }

    [Fact]
    public void GrabRejectsNonVideoAndDisguisedPlaylists()
    {
        var dir = Directory.CreateTempSubdirectory("velathumb").FullName;
        var bad = Path.Combine(dir, "bad.avi"); File.WriteAllText(bad, "not a video");
        Assert.Null(FrameGrabber.Grab(bad, 256));
        Assert.Null(FrameGrabber.Grab(m.Song, 256));
        // 伪装成视频的播放列表不能让我们去打开别的文件或联网
        var srv = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); srv.Start();
        try
        {
            var url = $"http://127.0.0.1:{((System.Net.IPEndPoint)srv.LocalEndpoint).Port}/a.ts";
            foreach (var (n, body) in new[] { ("a.mp4", $"#EXTM3U\n{url}\n"), ("b.mp4", $"#EXTM3U\n#EXT-X-TARGETDURATION:5\n#EXTINF:5,\n{url}\n#EXT-X-ENDLIST\n"), ("c.mkv", $"#EXTM3U\n{m.Ep(1)}\n"), ("d.mkv", $"# mpv EDL v0\n{m.Ep(1)}\n") })
            {
                var p = Path.Combine(dir, n); File.WriteAllText(p, body);
                Assert.Null(FrameGrabber.Grab(p, 64));
            }
            Assert.False(srv.Pending());
        }
        finally { srv.Stop(); Directory.Delete(dir, true); }
    }

    [Fact]
    public void OpensFileWithSiblingsTracksAndChapters()
    {
        using var h = new Host(); h.P.Open([m.Ep(2)]);
        h.Until(() => h.P.Playlist.Count == 3 && h.P.Position > 0.2 && h.P.Chapters.Count == 2 && h.P.Playlist.Any(p => p.Current), "loaded");
        Assert.Equal([m.Ep(1), m.Ep(2), m.Ep(10)], h.P.Playlist.Select(p => p.Path));
        Assert.Equal(m.Ep(2), h.P.Playlist.Single(p => p.Current).Path); Assert.Equal(m.Ep(2), h.P.FilePath);
        Assert.Equal(2, h.P.Tracks.Count(t => t.Type == "audio")); Assert.True(h.P.HasVideo); Assert.False(h.P.IsAudioOnly);
        h.P.Next(); h.Until(() => h.P.FilePath == m.Ep(10), "next");
        h.P.PlayIndex(0); h.Until(() => h.P.FilePath == m.Ep(1), "index");
    }

    [Fact]
    public void ControlsPlayback()
    {
        using var h = new Host(new Settings { AutoLoadSiblings = false }); h.P.Open([m.Ep(1)]); h.Until(() => h.P.Position > 0, "play");
        h.P.TogglePause(); h.Until(() => h.P.Paused, "pause");
        h.P.Seek(60); h.Until(() => Math.Abs(h.P.Position - 60) < 0.3 && h.P.CurrentChapter == 1, "seek");
        h.P.RunMpv("multiply speed 2.0"); h.Until(() => h.P.Speed == 2, "speed");
        h.P.SetVolume(999); h.Until(() => h.P.Volume == 130, "volume clamp");
        h.P.RunMpv("ab-loop"); h.Until(() => h.P.LoopA is > 59 and < 61, "loop a");
        h.P.CycleLoop(); h.Until(() => h.P.LoopPlaylist == "inf", "loop list"); h.P.CycleLoop(); h.Until(() => h.P.LoopFile == "inf" && h.P.LoopPlaylist == "no", "loop one"); h.P.CycleLoop(); h.Until(() => h.P.LoopFile == "no", "loop off");
        h.P.SelectTrack("aid", 2); h.Until(() => h.P.Tracks.Any(t => t is { Type: "audio", Id: 2, Selected: true }), "aid");
        Assert.Contains(h.Osd, o => o.Contains("2x"));
    }

    [Fact]
    public void RestartsFromTheEnd()
    {
        using var h = new Host(new Settings { AutoLoadSiblings = false }); h.P.Open([m.Song]); h.Until(() => h.P.Position > 0, "play"); Assert.True(h.P.IsAudioOnly);
        h.P.Seek(19.8); h.Until(() => h.P.Paused, "eof"); h.P.TogglePause(); h.Until(() => !h.P.Paused && h.P.Position is > 0 and < 5, "restart");
    }

    [Fact]
    public void ResumesPosition()
    {
        var hist = new History(Path.Combine(m.Dir, "hist.json")); hist.Record(m.Ep(1), "x", 100, 42);
        using var h = new Host(new Settings { AutoLoadSiblings = false }, hist); h.P.Open([m.Ep(1)]); h.Until(() => h.P.Position > 0, "play"); Assert.InRange(h.P.Position, 41, 46);
    }

    [Fact]
    public void StateIsCurrentWhenFileLoadedFires()
    {
        var seen = new List<(string, bool, double)>(); using var h = new Host(new Settings { AutoLoadSiblings = false });
        h.H.Record(m.Ep(2), "x", 100, 42);
        h.P.FileLoaded += () => { h.P.RecordOpened(); seen.Add((h.P.FilePath, h.P.IsAudioOnly, Math.Round(h.P.Duration))); };
        h.P.Open([m.Song]); h.Until(() => seen.Count == 1, "song"); h.P.Open([m.Ep(2)]); h.Until(() => seen.Count == 2, "video");
        Assert.Equal([(m.Song, true, 20), (m.Ep(2), false, 100)], seen); Assert.Equal(42, h.H.ResumePosition(m.Ep(2)));
    }

    [Fact]
    public void LoadsSubtitleWithFileAndEqualizerAndFilters()
    {
        using var h = new Host(new Settings { AutoLoadSiblings = false }); h.P.Open([m.Ep(1), m.Srt]);
        h.Until(() => h.P.Tracks.Any(t => t is { Type: "sub", External: true, Selected: true }), "sub");
        h.P.Settings.Equalizer[0] = 6; h.P.ApplyEqualizer(); h.Until(() => h.P.Mpv.Get("af")!.Contains("vela_eq"), "eq on");
        h.P.Settings.Equalizer[0] = 0; h.P.ApplyEqualizer(); h.Until(() => !h.P.Mpv.Get("af")!.Contains("vela_eq"), "eq off");
        Assert.Null(h.P.Mpv.CommandSync("vf", "add", "@t:lavfi=[hue=s=0]")); Assert.NotNull(h.P.Mpv.CommandSync("vf", "add", "@u:lavfi=[nosuchfilter]"));
    }

    [Fact]
    public void EveryDefaultMpvShortcutIsAccepted()
    {
        using var h = new Host(new Settings { AutoLoadSiblings = false }); h.P.Open([m.Ep(1), m.Srt]); h.Until(() => h.P.Position > 0, "play");
        var bad = Shortcuts.Defaults().Where(b => !b.Command.StartsWith('@') && b.Command != "stop").Select(b => (b.Command, h.P.Mpv.CommandString(b.Command))).Where(x => x.Item2 != null).ToList();
        Assert.Empty(bad);
    }

    [Fact]
    public void ReportsUnplayableFile()
    {
        var f = Path.Combine(m.Dir, "bad.bin"); File.WriteAllText(f, "not media");
        using var h = new Host(); h.P.Open([f]); h.Until(() => h.Osd.Count > 0, "error"); Assert.True(h.Osd[0].Length > 3);
    }

    [Fact]
    public void SettingOptionsAreValidForMpv()
    {
        using var c = new Vela.Mpv.MpvClient(); var s = new Settings { UserAgent = "x", YtdlPath = "yt" };
        Assert.Empty(PlayerCore.SettingOptions(s).Where(o => !c.Option(o.Item1, o.Item2)).Select(o => o.Item1));
    }

    [Fact]
    public void MakesThumbnails()
    {
        using var t = new Thumbnailer(); using var got = new BlockingCollectionOf(); t.Ready += got.Add; t.SetFile(m.Ep(1), 100);
        Assert.Null(t.Request(30)); var a = got.Take(); Assert.Equal((240, 135), (a.Width, a.Height)); Assert.True(a.Bgra.Distinct().Count() > 10);
        Assert.NotNull(t.Request(30)); Assert.Null(t.Request(80)); Assert.NotEqual(a.Bgra, got.Take().Bgra);
    }
    sealed class BlockingCollectionOf : IDisposable
    {
        readonly System.Collections.Concurrent.BlockingCollection<Thumbnail> _c = [];
        public void Add(Thumbnail t) => _c.Add(t);
        public Thumbnail Take() { Assert.True(_c.TryTake(out var t, 10000), "no thumbnail"); return t!; }
        public void Dispose() => _c.Dispose();
    }
}
