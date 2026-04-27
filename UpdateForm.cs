using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WackytownLauncher;

internal sealed class UpdateForm : Form
{
    private readonly Label _statusLabel = new();
    private readonly Label _versionLabel = new();
    private readonly ProgressBar _progress = new();
    private readonly Button _updateBtn = new();
    private readonly Button _playBtn = new();

    private readonly ReleasePuller _puller = new();
    private ReleaseInfo? _release;
    private CancellationTokenSource? _cts;

    public UpdateForm()
    {
        Text = "Wackytown Launcher";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(440, 200);
        BackColor = Color.FromArgb(30, 30, 36);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        _statusLabel.Text = "Checking for updates...";
        _statusLabel.AutoSize = false;
        _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        _statusLabel.Bounds = new Rectangle(20, 24, 400, 24);
        _statusLabel.Font = new Font("Segoe UI", 11F, FontStyle.Regular);

        _versionLabel.Text = "";
        _versionLabel.AutoSize = false;
        _versionLabel.TextAlign = ContentAlignment.MiddleCenter;
        _versionLabel.ForeColor = Color.LightGray;
        _versionLabel.Bounds = new Rectangle(20, 56, 400, 20);

        _progress.Bounds = new Rectangle(20, 90, 400, 18);
        _progress.Style = ProgressBarStyle.Marquee;
        _progress.MarqueeAnimationSpeed = 30;

        _updateBtn.Text = "Update Now";
        _updateBtn.Bounds = new Rectangle(80, 130, 130, 40);
        _updateBtn.FlatStyle = FlatStyle.Flat;
        _updateBtn.BackColor = Color.FromArgb(70, 130, 230);
        _updateBtn.ForeColor = Color.White;
        _updateBtn.FlatAppearance.BorderSize = 0;
        _updateBtn.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _updateBtn.Visible = false;
        _updateBtn.Click += async (_, _) => await BeginUpdateAsync();

        _playBtn.Text = "Play Anyway";
        _playBtn.Bounds = new Rectangle(230, 130, 130, 40);
        _playBtn.FlatStyle = FlatStyle.Flat;
        _playBtn.BackColor = Color.FromArgb(60, 60, 70);
        _playBtn.ForeColor = Color.White;
        _playBtn.FlatAppearance.BorderSize = 0;
        _playBtn.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        _playBtn.Visible = false;
        _playBtn.Click += (_, _) => LaunchAndExit();

        Controls.Add(_statusLabel);
        Controls.Add(_versionLabel);
        Controls.Add(_progress);
        Controls.Add(_updateBtn);
        Controls.Add(_playBtn);

        Shown += async (_, _) => await OnShownAsync();
    }

    private async Task OnShownAsync()
    {
        _cts = new CancellationTokenSource();

        var exe = Path.Combine(UpdateChecker.InstallDir, LauncherConfig.GameExeName);
        var gameInstalled = File.Exists(exe);

        try
        {
            _release = await _puller.GetLatestAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Couldn't check for updates: {Truncate(ex.Message, 80)}";
            await Task.Delay(900);
            if (gameInstalled) LaunchAndExit();
            else ShowFirstRunNoNetwork();
            return;
        }

        if (_release == null)
        {
            if (gameInstalled)
            {
                _statusLabel.Text = "No release available — launching local version.";
                await Task.Delay(600);
                LaunchAndExit();
            }
            else
            {
                MessageBox.Show(
                    "No game release was found and no local copy is installed.\nCheck back later.",
                    "Wackytown Launcher", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Application.Exit();
            }
            return;
        }

        var local = UpdateChecker.LocalVersion;
        var needsUpdate = !gameInstalled || UpdateChecker.IsNewer(_release.Version, local);

        if (!needsUpdate)
        {
            _statusLabel.Text = "Up to date";
            _versionLabel.Text = $"v{local}";
            await Task.Delay(500);
            LaunchAndExit();
            return;
        }

        _progress.Style = ProgressBarStyle.Continuous;
        _progress.Value = 0;
        _statusLabel.Text = gameInstalled ? "Update available" : "Game ready to install";
        _versionLabel.Text = gameInstalled
            ? $"v{local}  →  v{_release.Version}"
            : $"v{_release.Version}";
        _updateBtn.Text = gameInstalled ? "Update Now" : "Install";
        _updateBtn.Visible = true;
        _playBtn.Visible = gameInstalled;
    }

    private void ShowFirstRunNoNetwork()
    {
        MessageBox.Show(
            "Couldn't reach the update server, and the game isn't installed yet.\n" +
            "Connect to the internet and try again.",
            "Wackytown Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        Application.Exit();
    }

    private async Task BeginUpdateAsync()
    {
        if (_release == null || _cts == null) return;

        _updateBtn.Enabled = false;
        _playBtn.Enabled = false;
        _statusLabel.Text = "Downloading...";
        _progress.Value = 0;

        var temp = Path.Combine(Path.GetTempPath(), $"wackytown-update-{Guid.NewGuid():N}.zip");
        var progress = new Progress<(long bytes, long total)>(p =>
        {
            if (p.total > 0)
            {
                var pct = (int)Math.Min(100, (p.bytes * 100) / p.total);
                _progress.Value = pct;
                _statusLabel.Text = $"Downloading... {pct}%";
            }
            else
            {
                _statusLabel.Text = $"Downloading... {FormatBytes(p.bytes)}";
            }
        });

        try
        {
            await _puller.DownloadAsync(_release.DownloadUrl, temp, progress, _cts.Token);

            _progress.Style = ProgressBarStyle.Marquee;
            await UpdateChecker.ApplyUpdateAsync(
                temp,
                new Progress<string>(s => _statusLabel.Text = s),
                _cts.Token);

            UpdateChecker.WriteLocalVersion(_release.Version);
            _statusLabel.Text = "Update complete — launching...";
            await Task.Delay(400);
            LaunchAndExit();
        }
        catch (OperationCanceledException)
        {
            try { File.Delete(temp); } catch { }
        }
        catch (Exception ex)
        {
            try { File.Delete(temp); } catch { }
            var gameInstalled = File.Exists(Path.Combine(UpdateChecker.InstallDir, LauncherConfig.GameExeName));
            MessageBox.Show(
                $"Update failed: {ex.Message}" + (gameInstalled
                    ? "\n\nThe game will launch with the current version."
                    : ""),
                "Wackytown Launcher",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (gameInstalled) LaunchAndExit();
            else Application.Exit();
        }
    }

    private void LaunchAndExit()
    {
        var exe = Path.Combine(UpdateChecker.InstallDir, LauncherConfig.GameExeName);
        if (!File.Exists(exe))
        {
            MessageBox.Show(
                $"Game executable not found:\n{exe}",
                "Wackytown Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = true,
                WorkingDirectory = UpdateChecker.InstallDir
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Couldn't launch game: {ex.Message}",
                "Wackytown Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        Application.Exit();
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "...";

    private static string FormatBytes(long n)
    {
        if (n < 1024) return $"{n} B";
        double v = n;
        string[] units = { "KB", "MB", "GB", "TB" };
        int i = -1;
        do { v /= 1024; i++; } while (v >= 1024 && i < units.Length - 1);
        return $"{v:0.0} {units[i]}";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        try { _cts?.Cancel(); } catch { }
        _puller.Dispose();
        base.OnFormClosing(e);
    }
}
