# Wackytown Launcher

Auto-updating launcher for **The Wackytown Game**. Distributed as a single-file
Windows executable. On startup it checks the project's GitHub Releases for a
newer game build and offers to download/install before launching the game.

## How it works

1. User runs `Wackytown Launcher.exe` (sits next to the Unity build).
2. Launcher hits `GET https://api.github.com/repos/{owner}/{repo}/releases/latest`.
3. It looks for an asset named `wackytown-game-v{version}.zip`.
4. Compares the release tag to `version.txt` in the install dir (defaults to `0.0.0`).
5. If newer, shows a small dialog: **Update Now** / **Play Anyway**.
   - **Update Now** → downloads zip to `%TEMP%`, extracts over the install dir,
     writes new version to `version.txt`, launches the game, exits.
   - **Play Anyway** → launches the game with the existing files, exits.
6. If up-to-date, launches the game after a brief flash.
7. If GitHub is unreachable, launches the local copy. (On first run with no
   internet AND no game installed, shows an error and exits.)

The launcher's own `.exe` is **never** overwritten by an update — only the game
files inside the install dir are replaced. Self-updating the launcher is out of
scope for v1.

## Project layout

```
WackytownLauncher/
  WackytownLauncher.csproj   project + publish settings
  app.manifest               DPI awareness, supportedOS GUIDs
  Program.cs                 entry point
  LauncherForm.cs            WinForms UI (status + buttons + progress)
  UpdateService.cs           GitHub release polling + download + extract
  README.md                  this file
  RELEASING.md               how to ship a new game version
```

## Configuring the GitHub repo

Before building, edit `UpdateService.cs` and replace the two placeholder
constants:

```csharp
public const string Owner = "OWNER_PLACEHOLDER";
public const string Repo  = "REPO_PLACEHOLDER";
```

with the real GitHub owner and repository name.

## Building

Requires the **.NET 8 SDK** (https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
cd "C:\Users\wacky\Documents\Ryland\WackytownLauncher"
dotnet publish -c Release -r win-x64 -o publish
```

The csproj already sets `PublishSingleFile=true` and `SelfContained=true`, so
the resulting `publish\Wackytown Launcher.exe` is a self-contained single-file
executable that does **not** require .NET to be installed on the user's
machine.

Expected size: ~70-90 MB (self-contained WinForms can't be trimmed
aggressively without breaking dynamic features). Acceptable as a one-time
download per user.

## Installing locally for testing

Copy `publish\Wackytown Launcher.exe` next to `The Wackytown Game.exe` and run
it. The launcher uses `AppContext.BaseDirectory` (its own folder) as the
install directory.

## Shipping new versions

See [RELEASING.md](./RELEASING.md).
