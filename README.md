# Drydock

> Your Windows apps, in dry dock: inspect them, update them, clean them up.

Drydock is a desktop app for Windows 10/11 that finds every app installed on your PC and lets you open, update and uninstall them — including the leftovers that other uninstallers leave behind.

**Status:** early development (phase 0: project structure). It is not usable yet.

## Planned features

- Finds every installed app on its own (registry, Microsoft Store/MSIX and WinGet): no lists to fill in by hand.
- Details for each app: size, location, version, publisher, install date and the last time you used it.
- Update queue: check for updates, queue them and install them one by one.
- Clean uninstall: removes leftover files and registry keys, with a quarantine so nothing is lost by mistake.
- Safe points: undo an uninstall or an update that went wrong.
- Search and filters, forgotten apps (unused for months, sorted by size), startup manager and export/import of your app list.
- Confirmations for dangerous actions, and a simulation mode.
- English, Spanish and Catalan.
- Everything stays on your PC: no telemetry.

## Download

Get the latest version from [Releases](https://github.com/Neko0770/drydock/releases) (Windows 10/11, x64):

- `Neko0770.Drydock-win-Setup.exe` installs Drydock for your user (no admin needed) and keeps it up to date.
- `Neko0770.Drydock-win-Portable.zip` runs without installing; it can also update itself.

Drydock checks for new versions on start and every 12 hours. You choose in Settings whether it updates by itself;
mandatory updates (for example, security fixes) always install, when you close Drydock.

## Building from source

Requirements: Windows 10/11 and the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```cmd
git clone https://github.com/Neko0770/drydock.git
cd drydock
dotnet build
dotnet test
dotnet run --project src/Drydock.App
```

## Project structure

| Project | What it does |
|---|---|
| `src/Drydock.App` | Desktop UI (Avalonia, MVVM) |
| `src/Drydock.Core` | Models and logic, with no Windows APIs |
| `src/Drydock.Windows` | Reads apps from Windows (registry, MSIX, WinGet…) |
| `src/Drydock.Data` | Local database (EF Core + SQLite) |
| `src/Drydock.Elevator` | Small helper that runs the operations that need admin rights |
| `tests/Drydock.Core.Tests` | Unit tests |

## License

Drydock is free software released under the [GNU General Public License v3.0](LICENSE.txt).

© 2026 Neko0770
