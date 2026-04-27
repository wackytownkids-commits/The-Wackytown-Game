# Releasing The Wackytown

Players run **`Wackytown Launcher.exe`**. The launcher polls the GitHub
repository's *latest* release on each run and downloads
`wackytown-game-v{ver}.zip` whenever the version goes up.

So shipping a new release is three things:

1. Build the game in Unity (your normal workflow — nothing here automates Unity).
2. Zip the new game files as `wackytown-game-v{ver}.zip`.
3. `gh release create` with the zip attached, tagged `v{ver}`.

The launcher itself is rebuilt only when *its* C# code changes — see
[Rebuilding the launcher](#rebuilding-the-launcher).

---

## What goes in the game zip

| File / folder                                          | Ship?               |
| ------------------------------------------------------ | ------------------- |
| `The Wackytown Game.exe`                               | yes                 |
| `The Wackytown Game_Data\`                             | yes                 |
| `UnityPlayer.dll`                                      | yes                 |
| `UnityCrashHandler64.exe`                              | yes                 |
| `MonoBleedingEdge\`                                    | yes                 |
| `The Wackytown Game_BurstDebugInformation_DoNotShip\`  | **NO** (debug info) |

Do **not** include `Wackytown Launcher.exe`, `version.txt`, or any user save
data in the game zip — the launcher manages those itself.

The zip's *root* must contain the game files directly (no wrapping folder).
The launcher extracts the zip into its own directory; a wrapping folder
would put files one level too deep and the launcher would never find
`The Wackytown Game.exe`.

## 1. Build the game in Unity

Use your existing Unity build flow.

## 2. Zip the game files

From the directory containing the freshly-built game:

```powershell
$ver = "1.0.1"
tar -a -c -f "wackytown-game-v$ver.zip" `
    "The Wackytown Game.exe" `
    "The Wackytown Game_Data" `
    "UnityPlayer.dll" `
    "UnityCrashHandler64.exe" `
    "MonoBleedingEdge"
```

`tar -a` (built into Windows 10+) infers `.zip` from the filename. Or with
`Compress-Archive`:

```powershell
$ver = "1.0.1"
Compress-Archive -Path `
    "The Wackytown Game.exe", `
    "The Wackytown Game_Data", `
    "UnityPlayer.dll", `
    "UnityCrashHandler64.exe", `
    "MonoBleedingEdge" `
    -DestinationPath "wackytown-game-v$ver.zip" -Force
```

The asset name **must** match `wackytown-game-v{ver}.zip` — the launcher
matches assets by that prefix and `.zip` extension.

## 3. Publish to GitHub Releases

Tag must be `v{ver}` (the launcher strips the leading `v` when comparing).

```powershell
$ver = "1.0.1"
gh release create "v$ver" "wackytown-game-v$ver.zip" `
    --repo wackytownkids-commits/The-Wackytown-Game `
    --title "Wackytown v$ver" `
    --notes "What's new in v$ver…"
```

As soon as that release is published, every running launcher will see the
new version on its next run and prompt the player to update.

To draft first and publish later, add `--draft`. The launcher only sees
*published* releases.

---

## Rebuilding the launcher

You only need to rebuild `Wackytown Launcher.exe` if you've changed code in
this folder. Players keep using the launcher exe they already have; the
launcher does **not** auto-update itself.

```powershell
cd C:\Users\wacky\Documents\Ryland\WackytownLauncher
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false
```

The published exe is at:

```
bin\Release\net8.0-windows\win-x64\publish\Wackytown Launcher.exe
```

If you're shipping a new launcher build, attach it to the same release as
the game zip so the latest-release page always has both:

```powershell
gh release upload "v$ver" "Wackytown Launcher.exe" `
    --repo wackytownkids-commits/The-Wackytown-Game --clobber
```

(Or pass it as an additional asset on the original `gh release create`
invocation.)

> **Why ~70 MB?** `.NET 8 + Windows Forms + self-contained + single-file`.
> Trimming is blocked by `NETSDK1175` for WinForms. The trade-off is that
> players need nothing pre-installed.

## What players download

Tell players to grab `Wackytown Launcher.exe` from the
[latest release](https://github.com/wackytownkids-commits/The-Wackytown-Game/releases/latest)
and run it from any folder. The launcher pulls the game zip into the same
folder on first run.

## Troubleshooting

- **"No update is showing"** — the player is already on the latest tag.
  Bump the version and publish a new release.
- **"Couldn't check for updates"** — the GitHub API is unreachable or rate
  limited. Unauthenticated GitHub API calls are limited to 60/hr per IP;
  this is plenty for normal use.
- **"Access denied" during extract** — the game is still running. Close
  every `The Wackytown Game.exe` instance and retry.
- **Shipped a bad release** — delete or unpublish it on GitHub. The
  launcher always reads `releases/latest`, so the previous published
  release becomes authoritative again.
