# <img src="docs/icon.png" width="40" align="top"> Meme Text (Paint.NET effect)

Classic meme text for Paint.NET 5.2+: white Impact (configurable) with a black
(configurable) outline and a drop shadow, previewed live on the canvas as you type.

![Example](docs/example.png)

**Menu:** Effects > Text Formations > Meme Text

## Download
Grab the latest from [Releases](https://github.com/mikesimone/paintnet-memetext/releases/latest):
- **MemeText-x.y.z.msi** - double-click installer, no admin rights needed. Close Paint.NET first.
- **MemeText-x.y.z.zip** - just the DLL: copy `MemeText.dll` into
  `Documents\paint.net App Files\Effects` (create the folders if needed) and restart Paint.NET.

Both work with the classic and Microsoft Store editions of Paint.NET. Requires Paint.NET **5.2 or newer**.

## Controls
| Control | Default | Notes |
|---|---|---|
| Text | (empty) | Multi-line; wraps at *Wrap width* |
| Font / size / Bold / ALL CAPS | Impact, 72 px, off, on | |
| Wrap width | 90% of the canvas/selection | |
| Position | near the top | Drag the crosshair; centre = middle of the selection |
| Text color / Outline color | white / black | |
| Outline width | locked at **5% of font size** | Uncheck the lock to unlock the slider (0-30%) |
| Drop shadow | on, black, 70%, 8 px, -90° (straight down), 4 px softness | Angle uses the dial: 0° = right, -90° = down |

Every setting except the text itself is remembered between sessions in
`%APPDATA%\MemeText\settings.json` (a plugin DLL can't rewrite itself while
Paint.NET has it loaded, so the settings live beside it).

Works on the active selection: with a selection, text is laid out and wrapped
inside it; with none, the whole layer.

## Build / install
Needs the .NET 11 SDK (Paint.NET 5.2 runs on .NET 11) and Paint.NET installed in
`C:\Program Files\paint.net` (override with `-p:PdnDir=...`).

```powershell
.\install.ps1   # builds Release, copies MemeText.dll to Documents\paint.net App Files\Effects
```
Restart Paint.NET after installing.

`test/` is a console harness that renders the text engine to a PNG without
Paint.NET (`dotnet run --project test -- render out.png`).

## Release packaging
```powershell
.\package.ps1 -Version 1.0.0
```
Produces in `dist\` (git-ignored):
- `MemeText-<ver>.zip` - the DLL plus `README.txt` install steps. This is the forum-standard download.
- `MemeText-<ver>.msi` - per-user installer (WiX 5, no admin prompt) that drops `MemeText.dll` into
  `Documents\paint.net App Files\Effects` (works for classic and Store Paint.NET). Upgrades in place
  via a fixed UpgradeCode; uninstall removes only this DLL. Bump `-Version` for each release.
