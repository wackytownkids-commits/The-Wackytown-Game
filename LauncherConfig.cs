namespace WackytownLauncher;

internal static class LauncherConfig
{
    // GitHub repository hosting both the launcher source and the game release zips.
    public const string Owner = "wackytownkids-commits";
    public const string Repo = "The-Wackytown-Game";

    // Filename of the game executable that lives next to the launcher after install.
    public const string GameExeName = "The Wackytown Game.exe";

    // Released zip assets must be named like wackytown-game-v1.0.0.zip.
    public const string AssetPrefix = "wackytown-game-v";
    public const string AssetExtension = ".zip";

    // Local file recording the installed game version. Created on first successful install.
    public const string VersionFileName = "version.txt";
    public const string DefaultLocalVersion = "0.0.0";

    // User-Agent for GitHub API calls (GitHub requires one).
    public const string UserAgent = "WackytownLauncher/1.0";
}
