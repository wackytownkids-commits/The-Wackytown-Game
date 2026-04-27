using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WackytownLauncher;

internal sealed record ReleaseInfo(string Version, string DownloadUrl, string AssetName, long AssetSize);

internal sealed class ReleasePuller : IDisposable
{
    private readonly HttpClient _http;

    public ReleasePuller()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(LauncherConfig.UserAgent);
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<ReleaseInfo?> GetLatestAsync(CancellationToken ct)
    {
        var url = $"https://api.github.com/repos/{LauncherConfig.Owner}/{LauncherConfig.Repo}/releases/latest";
        using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
        var root = doc.RootElement;

        var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        var version = UpdateChecker.NormalizeVersion(tag);
        if (string.IsNullOrEmpty(version)) return null;

        if (!root.TryGetProperty("assets", out var assets)) return null;

        foreach (var asset in assets.EnumerateArray())
        {
            var name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            if (!name.StartsWith(LauncherConfig.AssetPrefix, StringComparison.OrdinalIgnoreCase)) continue;
            if (!name.EndsWith(LauncherConfig.AssetExtension, StringComparison.OrdinalIgnoreCase)) continue;

            var dl = asset.TryGetProperty("browser_download_url", out var d) ? d.GetString() ?? "" : "";
            if (string.IsNullOrEmpty(dl)) continue;

            var size = asset.TryGetProperty("size", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64() : 0L;
            return new ReleaseInfo(version, dl, name, size);
        }
        return null;
    }

    public async Task DownloadAsync(string url, string destPath, IProgress<(long bytes, long total)> progress, CancellationToken ct)
    {
        using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength ?? 0L;

        await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var dest = File.Create(destPath);

        var buf = new byte[81920];
        long read = 0;
        int n;
        long lastReport = 0;
        while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
            await dest.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
            read += n;
            if (read - lastReport >= 65536 || read == total)
            {
                lastReport = read;
                progress.Report((read, total));
            }
        }
        progress.Report((read, total));
    }

    public void Dispose() => _http.Dispose();
}
