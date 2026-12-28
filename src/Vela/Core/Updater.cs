using System.Security.Cryptography;
using System.Text.Json;

namespace Vela.Core;

/// <param name="Sha256">GitHub 为附件计算的摘要（小写十六进制），没有时为空，此时不允许自动安装。</param>
public sealed record UpdateInfo(Version Version, string Notes, string Page, string File, string Url, long Size, string Sha256)
{
    public bool CanInstall => Url != "" && Sha256.Length == 64;
}

/// <summary>从 GitHub Releases 检查新版本并下载安装程序。只读取公开信息，不发送任何用户数据。</summary>
public sealed class Updater(HttpClient http, string? api = null)
{
    public const string Repo = "bardonnie/vela-player";
    const string DownloadPrefix = "https://github.com/" + Repo + "/releases/download/";
    public const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";

    public static Version Current { get; } = Normalize(typeof(Updater).Assembly.GetName().Version ?? new Version(0, 0, 0));
    public static string Folder => Path.Combine(Path.GetTempPath(), "VelaUpdate");
    static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    /// <summary>返回最新正式版；没有发布过时返回 null。是否比当前新由调用方判断。</summary>
    public async Task<UpdateInfo?> Latest(CancellationToken ct = default)
    {
        using var r = new HttpRequestMessage(HttpMethod.Get, api ?? $"https://api.github.com/repos/{Repo}/releases/latest");
        r.Headers.TryAddWithoutValidation("User-Agent", "VelaPlayer");
        r.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
        using var resp = await http.SendAsync(r, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return Parse(await resp.Content.ReadAsStringAsync(ct));
    }

    public static UpdateInfo? Parse(string json)
    {
        using var d = JsonDocument.Parse(json);
        var j = d.RootElement;
        static string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        static bool B(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
        if (B(j, "draft") || B(j, "prerelease") || !Version.TryParse(S(j, "tag_name").TrimStart('v', 'V'), out var ver)) return null;
        ver = Normalize(ver);
        string file = "", url = "", sha = ""; long size = 0;
        if (j.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            foreach (var a in assets.EnumerateArray())
            {
                // 文件名和地址都必须与预期一致，不接受指向别处的链接
                var name = $"VelaSetup-{ver}.exe"; var link = S(a, "browser_download_url");
                if (S(a, "name") != name || !link.StartsWith(DownloadPrefix, StringComparison.Ordinal)) continue;
                file = name; url = link; size = a.TryGetProperty("size", out var n) && n.TryGetInt64(out var l) ? l : 0;
                var digest = S(a, "digest");
                if (digest.StartsWith("sha256:")) sha = digest[7..].ToLowerInvariant();
            }
        // 说明里的校验值是给手动下载的人看的，提示窗口里不需要
        var notes = S(j, "body").ReplaceLineEndings("\n"); var cut = notes.IndexOf("SHA-256", StringComparison.Ordinal); if (cut >= 0) notes = notes[..cut];
        return new UpdateInfo(ver, notes.Replace("`", "").Trim(), $"https://github.com/{Repo}/releases/tag/v{ver}", file, url, size, sha);
    }

    /// <summary>下载安装程序并核对大小和 SHA-256，返回本地路径。不匹配时删除文件并抛出 InvalidDataException。</summary>
    public async Task<string> Download(UpdateInfo u, Action<double> progress, CancellationToken ct, string? folder = null)
    {
        if (!u.CanInstall) throw new InvalidDataException("no verifiable installer");
        folder ??= Folder; Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, u.File), part = path + ".part";
        try
        {
            using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
            stall.CancelAfter(30000);
            using var resp = await http.GetAsync(u.Url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
            resp.EnsureSuccessStatusCode();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long got = 0;
            await using (var src = await resp.Content.ReadAsStreamAsync(stall.Token))
            await using (var dst = File.Create(part))
            {
                var buf = new byte[1 << 17]; int n;
                while ((n = await src.ReadAsync(buf, stall.Token)) > 0)
                {
                    stall.CancelAfter(30000); // 30 秒没有新数据才算超时
                    got += n;
                    if (got > u.Size) throw new InvalidDataException("size mismatch");
                    hash.AppendData(buf, 0, n);
                    await dst.WriteAsync(buf.AsMemory(0, n), stall.Token);
                    progress((double)got / u.Size);
                }
            }
            if (got != u.Size || Convert.ToHexStringLower(hash.GetHashAndReset()) != u.Sha256) throw new InvalidDataException("checksum mismatch");
            File.Move(part, path, true);
            return path;
        }
        catch { try { File.Delete(part); } catch (IOException) { } throw; }
    }

    /// <summary>清掉上次更新留下的安装程序。</summary>
    public static void CleanUp()
    {
        try { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
