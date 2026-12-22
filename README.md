# Icon Forge

[![Release](https://img.shields.io/github/v/release/kreaton/IconForge)](https://github.com/kreaton/IconForge/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![WPF](https://img.shields.io/badge/UI-WPF-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/IconForge?style=flat&logo=github&color=yellow)](https://github.com/kreaton/IconForge/stargazers)

⭐ If Icon Forge earns a place on your machine, [star it on GitHub](https://github.com/kreaton/IconForge). It's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download the installer](https://github.com/kreaton/IconForge/releases/latest/download/IconForge-win-Setup.exe)** · [How to install](#install)

![Icon Forge with a sailing-boat logo shown in every Windows and web icon size](images/screenshot.png)

**One PNG in, a full icon set for Windows and the web out.**

Drop a PNG on the window, adjust trimming, padding and colours, and see every size at once, plus how the icon looks in a browser tab, on the Windows taskbar and desktop, and on an iPhone or Android home screen. Then export a multi-size `app.ico`, favicons, Apple and Android icons, a web app manifest and the `<link>` tags for your page in one go.

## Install

**[Download the installer](https://github.com/kreaton/IconForge/releases/latest/download/IconForge-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it.

The installer isn't code-signed and not many people have downloaded it yet, so expect warnings along the way.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

**You only need to install it once: the app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

## Use

1. Drop a PNG on the window, or choose **Open PNG**. Square, 512 px or larger works best.
2. Adjust trimming, fit, padding and colours. The previews update as you go.
3. Check the **All sizes** and **In context** tabs. **Magnify small sizes** shows the pixels of the 16 and 24 px icons.
4. Choose **Export icons** and pick a folder.

## What you get

| File | Contents |
|---|---|
| `windows/app.ico` | 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 px (you pick which) |
| `windows/single/*.ico` | Optional, one file per size |
| `web/favicon.ico` | 16, 32, 48 px |
| `web/favicon-{16,32,48,96}x*.png` | PNG favicons |
| `web/apple-touch-icon.png` | 180 px, opaque |
| `web/icon-192.png`, `icon-512.png` | Web app icons |
| `web/icon-maskable-512.png` | Android adaptive icon, art inside the safe circle |
| `web/site.webmanifest` | Web app manifest |
| `web/head-snippet.html` | `<link>` tags to paste into `<head>` |

To use the Windows icon in your own app, add this to its `.csproj`:

```xml
<ApplicationIcon>app.ico</ApplicationIcon>
```

## Keyboard shortcuts

| Key | Action |
| --- | --- |
| Ctrl+O | Open a PNG |
| Ctrl+E | Export icons |
| F1 | About |

## Good to know

- The blue bar at the top holds **Open PNG** and **Export icons**, and **About** at the right.
- Everything happens on your PC. The only network traffic is the update check against this repository's releases.
- The version is shown in **About**, with the build time and commit.

## Credits

Made by Per Hejndorf, with Claude (Anthropic). Resizing and the PNG and ICO writers are the app's own code; no image libraries are used.

- [Velopack](https://velopack.io), for installs and updates

© 2026 Per Hejndorf

---

## For developers

The app is built with WPF on .NET 10, and installs and updates use Velopack.

| Folder | What's there |
|---|---|
| `src/IconForge.Core` | Trimming, resizing, PNG and ICO writing, and the export of the whole set. Platform independent |
| `src/IconForge.Desktop` | The WPF app: title bar, settings, previews, About, background updates |
| `tests/IconForge.Tests` | A console test runner that needs no NuGet packages |
| `tools/make_icon.py` | Draws `src/IconForge.Desktop/app.ico` and `tools/app-512.png` (Python with Pillow) |

### Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You can also open `IconForge.slnx` in a Visual Studio version that supports .NET 10.

```powershell
dotnet build IconForge.slnx
```

```powershell
dotnet run --project src/IconForge.Desktop
```

```powershell
dotnet run --project tests/IconForge.Tests
```

### Releases

Every push to `main` tests, builds and publishes the next version as a GitHub release (`.github/workflows/release.yml`, which runs `src/IconForge.Desktop/BuildRelease.ps1` with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build an installer locally without publishing, run `src\IconForge.Desktop\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

The repository must stay public, because the update check reads its releases without logging in.

### Versioning

Major.Minor is set by hand in [`Directory.Build.props`](Directory.Build.props). `BuildRelease.ps1` continues the patch number from the latest GitHub release with that Major.Minor; local builds are x.y.0. The .NET SDK adds the git commit, and `Directory.Build.props` stamps the build time.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/IconForge/blob/changelog/CHANGELOG.md) for what changed in each release. It is rebuilt from the commit history after every release (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

Icon Forge is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by Microsoft, Apple, Google or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the platforms the icons are made for.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library the project uses, with version, licence, source and whether it was modified. It also records where the icon and images came from and how they are licensed.
<!-- notices:end -->
