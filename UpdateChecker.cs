using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace WackytownLauncher;

internal static class UpdateChecker
{
    public static string InstallDir => AppContext.BaseDirectory;

    private static string VersionFilePath => Path.Combine(InstallDir, LauncherConfig.VersionFileName);

    public static string LocalVersion
    {
        get
        {
            try
            {
                if (File.Exists(VersionFilePath))
                {
                    var v = File.ReadAllText(VersionFilePath).Trim();
                    if (!string.IsNullOrWhiteSpace(v)) return NormalizeVersion(v);
                }
            }
            catch { /* fall through to default */ }
            return LauncherConfig.DefaultLocalVersion;
        }
    }

    public static void WriteLocalVersion(string version)
    {
        File.WriteAllText(VersionFilePath, NormalizeVersion(version));
    }

    public static string NormalizeVersion(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return "";
        var v = tag.Trim();
        if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = v[1..];
        return v;
    }

    public static bool IsNewer(string remote, string local)
    {
        if (TryParseSemver(remote, out var r) && TryParseSemver(local, out var l))
        {
            return r > l;
        }
        return !string.Equals(NormalizeVersion(remote), NormalizeVersion(local), StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseSemver(string s, out Version v)
    {
        v = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = NormalizeVersion(s);
        var dash = s.IndexOf('-');
        if (dash >= 0) s = s[..dash];
        if (Version.TryParse(s, out var parsed))
        {
            v = parsed;
            return true;
        }
        return false;
    }

    public static async Task ApplyUpdateAsync(string zipPath, IProgress<string> status, CancellationToken ct)
    {
        await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            status.Report("Installing...");
            ExtractOver(zipPath, InstallDir, ct);
            try { File.Delete(zipPath); } catch { /* best effort */ }
        }, ct).ConfigureAwait(false);
    }

    private static void ExtractOver(string zipPath, string destDir, CancellationToken ct)
    {
        var selfFull = ResolveSelfPath();
        var destFull = Path.GetFullPath(destDir).TrimEnd(Path.DirectorySeparatorChar);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();

            // Skip pure directory entries
            if (string.IsNullOrEmpty(entry.Name)) continue;

            var rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
            var target = Path.GetFullPath(Path.Combine(destFull, rel));

            // Zip-slip protection: target must stay inside destDir
            if (!target.StartsWith(destFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(target, destFull, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Never overwrite the running launcher (Windows would lock it anyway).
            if (!string.IsNullOrEmpty(selfFull) && string.Equals(target, selfFull, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Skip the version.txt — we write it ourselves after a successful install.
            if (string.Equals(Path.GetFileName(target), LauncherConfig.VersionFileName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Path.GetDirectoryName(target), destFull, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    private static string ResolveSelfPath()
    {
        try
        {
            var p = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(p)) return Path.GetFullPath(p);
        }
        catch { }
        try
        {
            var loc = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(loc)) return Path.GetFullPath(loc);
        }
        catch { }
        return "";
    }
}
