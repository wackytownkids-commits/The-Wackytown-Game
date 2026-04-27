# Wackytown Launcher

A small Windows launcher that auto-updates the Unity game **The Wackytown**
from GitHub Releases. Players install the launcher exe once; it keeps the
game patched on every run.

## How it works

On launch, the launcher:

1. Reads the local `version.txt` next to the launcher (default `0.0.0` if
   missing).
2. Calls
   `https://api.github.com/repos/wackytownkids-commits/The-Wackytown-Game/releases/latest`
   and finds an asset named `wackytown-game-v{version}.zip`.
3. Compares the remote tag to the local version.
4. If newer (or the game isn't installed yet), shows a small dialog with
   **Update Now** / **Play Anyway** buttons.
5. **Update Now** downloads the zip to `%TEMP%`, extracts over the launcher's
   directory, writes the new `version.txt`, launches the game, and exits.
6. **Play Anyway** (or no update available) just runs `The Wackytown Game.exe`
   and exits.

The launcher's own `.exe` is **never** overwritten by an update — only the
game files inside the install dir are replaced. The launcher does not
self-update; players keep the launcher exe they already have.

If the GitHub API can't be reached, the launcher falls back to running the
locally installed game. On a first run with no internet AND no game installed,
it shows an error and exits.

## Project layout

| File                 | Purpose                                              |
| -------------------- | ---------------------------------------------------- |
| `Program.cs`         | WinForms entry point.                                |
| `UpdateForm.cs`      | The "Checking…/Update available/Downloading" dialog. |
| `UpdateChecker.cs`   | Local version I/O, semver compare, zip extraction.   |
| `ReleasePuller.cs`   | GitHub Releases API + asset download.                |
| `LauncherConfig.cs`  | Owner/repo/asset-name constants.                     |

The owner and repo are baked into `LauncherConfig.cs` (no placeholders).

## Building

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false
```

Output:

```
bin\Release\net8.0-windows\win-x64\publish\Wackytown Launcher.exe
```

That single file is what you ship to players.

> **`PublishTrimmed=false`** — .NET 8 blocks trimming when Windows Forms is
> in use (`NETSDK1175`), so the exe lands around **70 MB** rather than the
> ~25 MB a trimmed self-contained build would give. Going framework-dependent
> would shrink it to a few MB but require players to pre-install .NET 8.

## Releasing

See [RELEASING.md](./RELEASING.md).
