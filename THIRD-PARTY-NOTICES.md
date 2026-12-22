# Third-party notices

**Icon Forge** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it.

_Last reviewed: 2026-12-21. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Velopack | 1.3.39-g8d2844f | MIT | [NuGet](https://www.nuget.org/packages/Velopack/1.3.39-g8d2844f) · [source](https://github.com/velopack/velopack) | No |

Resizing, trimming and the PNG and ICO writers are the project's own code. PNG files are read with WPF's built-in decoder.

## Assets

| Asset | Licence | Notes |
|---|---|---|
| App icon (`src/IconForge.Desktop/app.ico`) | MIT, as this repository | Drawn by `tools/make_icon.py` |
| Buy Me a Coffee button (`src/IconForge.Desktop/Assets/bmc-button.png`) | Buy Me a Coffee brand asset | Used as a link to the author's page |

## Used from Windows, not included

| Component | Notes |
|---|---|
| Segoe Fluent Icons | The icons on the title bar |

## Runtime requirements, not included

| Component | Licence | Source |
|---|---|---|
| .NET 10 Desktop Runtime | MIT | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0); the installer adds it when missing |
