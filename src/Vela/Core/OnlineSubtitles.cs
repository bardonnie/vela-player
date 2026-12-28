using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Vela.Core;

public sealed record SubtitleResult(string Source, string Id, string Name, string Lang, string Info);

/// <summary>在线字幕：OpenSubtitles.com 与 射手网(伪) assrt.net。两者都需要用户自己的 API Key。</summary>
public sealed class OnlineSubtitles(Settings settings, HttpClient http)
{
    const string OsApi = "https://api.opensubtitles.com/api/v1/";
    const string AsApi = "https://api.assrt.net/v1/sub/";

    public static HttpClient CreateClient(Settings s)
    {
        var h = new HttpClientHandler();
        if (Uri.TryCreate(s.Proxy, UriKind.Absolute, out var u)) h.Proxy = new System.Net.WebProxy(u);
        return new HttpClient(h) { Timeout = TimeSpan.FromSeconds(20) };
    }

    public bool Configured => settings.OpenSubtitlesKey != "" || settings.AssrtToken != "";

    /// <summary>OpenSubtitles 哈希：文件大小 + 首尾各 64KB 的 64 位小端求和。</summary>
    public static string? Hash(string file)
    {
        const int N = 65536;
        using var f = File.OpenRead(file);
        if (f.Length < N * 2) return null;
        ulong sum = (ulong)f.Length;
        var buf = new byte[N];
        foreach (var at in new[] { 0, f.Length - N })
        {
            f.Position = at; f.ReadExactly(buf);
            for (int i = 0; i < N; i += 8) unchecked { sum += BitConverter.ToUInt64(buf, i); }
        }
        return sum.ToString("x16");
    }

    HttpRequestMessage OsRequest(HttpMethod m, string path)
    {
        var r = new HttpRequestMessage(m, OsApi + path);
        r.Headers.Add("Api-Key", settings.OpenSubtitlesKey);
        r.Headers.TryAddWithoutValidation("User-Agent", "Vela v1.0");
        r.Headers.Add("Accept", "application/json");
        return r;
    }

    static async Task<JsonElement> Send(HttpClient c, HttpRequestMessage r)
    {
        using var resp = await c.SendAsync(r);
        if (!resp.IsSuccessStatusCode) throw new HttpRequestException($"{r.RequestUri!.Host}: HTTP {(int)resp.StatusCode}");
        return await resp.Content.ReadFromJsonAsync<JsonElement>();
    }

    static string S(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) ? v.ToString() : "";
    static IEnumerable<JsonElement> Arr(JsonElement e, string k) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : [];

    public async Task<(List<SubtitleResult> Results, List<string> Errors)> Search(string query, string? hash, string langs)
    {
        var results = new List<SubtitleResult>(); var errors = new List<string>();
        async Task Try(Func<Task> f)
        {
            try { await f(); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { errors.Add(e.Message); }
        }
        if (settings.OpenSubtitlesKey != "") await Try(async () =>
        {
            // 官方要求参数按字母序且小写，否则会被重定向
            var q = $"subtitles?languages={Uri.EscapeDataString(langs.ToLowerInvariant())}" + (hash != null ? "&moviehash=" + hash : "") + "&query=" + Uri.EscapeDataString(query.ToLowerInvariant());
            var j = await Send(http, OsRequest(HttpMethod.Get, q));
            foreach (var d in Arr(j, "data"))
            {
                if (!d.TryGetProperty("attributes", out var a)) continue;
                var f = Arr(a, "files").FirstOrDefault();
                if (S(f, "file_id") is not { Length: > 0 } id) continue;
                var name = S(a, "release") is { Length: > 0 } r ? r : S(f, "file_name");
                results.Add(new("OpenSubtitles", id, name, S(a, "language"), L.T("下载 ", "downloads ") + S(a, "download_count")));
            }
        });
        if (settings.AssrtToken != "") await Try(async () =>
        {
            var j = await Send(http, new(HttpMethod.Get, $"{AsApi}search?token={Uri.EscapeDataString(settings.AssrtToken)}&cnt=15&q={Uri.EscapeDataString(query)}"));
            if (S(j, "status") != "0") throw new HttpRequestException("assrt: " + S(j, "errmsg"));
            if (j.TryGetProperty("sub", out var sub))
                foreach (var d in Arr(sub, "subs"))
                {
                    var name = S(d, "native_name") is { Length: > 0 } n ? n : S(d, "videoname");
                    results.Add(new("assrt", S(d, "id"), name, d.TryGetProperty("lang", out var l) ? S(l, "desc") : "", S(d, "upload_time")));
                }
        });
        return (results, errors);
    }

    public async Task<string> Download(SubtitleResult r)
    {
        string url, name;
        if (r.Source == "assrt")
        {
            var j = await Send(http, new(HttpMethod.Get, $"{AsApi}detail?token={Uri.EscapeDataString(settings.AssrtToken)}&id={Uri.EscapeDataString(r.Id)}"));
            var d = j.TryGetProperty("sub", out var s) ? Arr(s, "subs").FirstOrDefault() : default;
            var file = Arr(d, "filelist").FirstOrDefault(f => Media.IsSubtitle(S(f, "f")));
            (url, name) = file.ValueKind == JsonValueKind.Object ? (S(file, "url"), S(file, "f")) : (S(d, "url"), S(d, "filename"));
            if (!Media.IsSubtitle(name)) throw new HttpRequestException(L.T("该条目是压缩包，暂不支持", "Archive results are not supported"));
        }
        else
        {
            var req = OsRequest(HttpMethod.Post, "download");
            req.Content = new StringContent(JsonSerializer.Serialize(new { file_id = long.Parse(r.Id) }), Encoding.UTF8, "application/json");
            var j = await Send(http, req);
            url = S(j, "link"); name = S(j, "file_name");
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) throw new HttpRequestException(L.T("没有下载地址", "No download link"));
        var data = await http.GetByteArrayAsync(u);
        // 文件名来自服务器：只取文件名部分并清除非法字符
        name = string.Concat(Path.GetFileName(name.Replace('\\', '/')).Split(Path.GetInvalidFileNameChars().Concat("<>:\"|?*").ToArray()));
        if (!Media.IsSubtitle(name)) name = "subtitle-" + r.Id + ".srt";
        var path = Path.Combine(AppPaths.Subtitles, name);
        await File.WriteAllBytesAsync(path, data);
        return path;
    }
}
