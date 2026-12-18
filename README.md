# C&C Remastered Ultrawide Fix

Removes the black side bars during missions in *Command & Conquer Remastered Collection* on ultrawide monitors. At 3440x1440 you see about 34% more of the map horizontally, and nothing is stretched.

The patcher is a small Windows program. You select `ClientG.exe`, it checks that the version is supported, saves a backup and applies the fix. The original can be restored with one click.

> **Single player only.** A wider view is an unfair advantage online. Restore the original before playing multiplayer.

## Usage

1. Close the game and start `CnC-Ultrawide-Patcher.exe` (see [Build](#build) to compile it yourself).
2. Select `ClientG.exe` in the game folder. In Steam: right-click the game > Manage > Browse local files.
3. Check the resolution and click **Patch**.

**Restore original** undoes the patch. A copy is also saved as `ClientG.exe.original`.

## Compatibility

| | |
|---|---|
| Game version | Steam. The EA App version has not been checked. |
| Supported `ClientG.exe` (SHA-256) | `d405ed389548be51c67740bb6309de10a5f02bdfc86324a10c9ad3b663c08897` |
| Aspect ratios | 16:9 to 32:9 |
| Tested in game | 3440x1440. Other resolutions are calculated. |

Any other file is rejected and left untouched. After a game update, the patcher may need an update too.

## Known limitations

- On maps narrower than the view, the game zooms in. This is most noticeable at 32:9.
- Classic graphics mode has not been checked and may still show bars.
- The program is not digitally signed, so Windows SmartScreen may show a warning.

## Build

Run `src/build.bat` on Windows. It uses the C# compiler that comes with Windows (.NET Framework 4) and creates `src/CnC-Ultrawide-Patcher.exe`. Nothing else needs to be installed.

## How it works

The [source code released by EA](https://github.com/electronicarts/CnC_Remastered_Collection) covers the game logic, but not the client that draws the map. That client, `ClientG.exe`, uses a fixed aspect ratio of 1.7775 (22752 x 12800 world units). The patcher replaces the six float constants that define it, where `a` is the new aspect ratio:

| File offset | Original | New value |
|---|---|---|
| `0x19BF238` | 1 / 22752 | 1 / (12800 · a) |
| `0x19BF240` | 0.5 / 1.7775 | 0.5 / a |
| `0x19BF244` | 1 / 1.7775 | 1 / a |
| `0x19BF248` | 1.7775 / 2 | a / 2 |
| `0x19BF258` | 1.7775 | a |
| `0x19BF274` | 22752 | 12800 · a |

To recognise a file, the patcher puts the original constants back in memory and compares the SHA-256 hash. This identifies original and patched files and rejects everything else.

## Disclaimer

Unofficial. Not affiliated with or endorsed by Electronic Arts or Petroglyph. This repository contains no game files. Use at your own risk.

## License

[MIT](LICENSE). This covers the patcher only, not the game.
