# Releasing a new version

The launcher pulls game updates from GitHub Releases. Each release must include
an asset named `wackytown-game-v{version}.zip` so the launcher can find it.

## What to include in the game zip

After building from Unity, the build output folder contains:

| File / folder                                  | Ship? |
|------------------------------------------------|-------|
| `The Wackytown Game.exe`                       | yes   |
| `The Wackytown Game_Data/`                     | yes   |
| `UnityPlayer.dll`                              | yes   |
| `UnityCrashHandler64.exe`                      | yes   |
| `MonoBleedingEdge/`                            | yes   |
| `The Wackytown Game_BurstDebugInformation_DoNotShip/` | **NO** — Unity literally puts "DoNotShip" in the name; debug symbols only |

Do **not** include `Wackytown Launcher.exe`, `version.txt`, or any user
save data in the game zip — the launcher manages those itself.

## Step-by-step

### 1. Build the game in Unity

Use the existing Unity build flow. Output goes wherever you've configured
Unity's Build Settings.

### 2. Zip the game files

From a fresh build folder containing only the files in the table above:

```powershell
# Adjust the version number for each release.
$version = "1.0.1"
Compress-Archive -Path `
    "The Wackytown Game.exe", `
    "The Wackytown Game_Data", `
    "UnityPlayer.dll", `
    "UnityCrashHandler64.exe", `
    "MonoBleedingEdge" `
    -DestinationPath "wackytown-game-v$version.zip" `
    -Force
```

The asset name **must** match the pattern `wackytown-game-v{version}.zip` — the
launcher looks for that prefix and `.zip` suffix when scanning release assets.

### 3. (Optional) Rebuild the launcher

Only do this if you've changed code in `WackytownLauncher/`:

```powershell
cd "C:\Users\wacky\Documents\Ryland\WackytownLauncher"
dotnet publish -c Release -r win-x64 -o publish
```

This produces `publish\Wackytown Launcher.exe`.

### 4. Bump the version tag and create the release

```powershell
$version = "1.0.1"

# From the launcher repo (or wherever you keep the release artifacts):
gh release create "v$version" `
    "wackytown-game-v$version.zip" `
    "publish\Wackytown Launcher.exe" `
    --title "v$version" `
    --notes "Release notes here." `
    --repo OWNER/REPO
```

Drop the `Wackytown Launcher.exe` argument if you didn't rebuild the launcher
this release. The game zip is the asset existing installs will pull.

### 5. Verify

- Run an existing local install of the launcher. It should detect the new
  version and offer to update.
- Try a clean install: download the new `Wackytown Launcher.exe` into an empty
  folder. It should detect that no game is installed and offer to install.

## Versioning rules

- Tag the release `v{semver}` (e.g. `v1.0.1`, `v1.2.0`). The launcher strips
  the leading `v` and parses with `System.Version`.
- Bump **patch** for bugfixes, **minor** for new features, **major** for
  breaking changes (e.g. a save-format change).
- Pre-release tags like `v1.1.0-beta.1` work but the launcher compares only the
  numeric portion.
