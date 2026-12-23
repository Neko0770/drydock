# Drydock

> Your Windows apps, in dry dock: inspect them, update them, clean them up.

Drydock is a free desktop app for Windows 10/11 that finds every app installed on your PC and lets you open, update and uninstall them, including the leftovers that other uninstallers leave behind. Its look is inspired by game launchers: your apps as cards, a page for each one and the downloads at the bottom.

**Status:** early public versions (0.1.x). It works, but it is young: read [Use it with care](#use-it-with-care).

![Drydock in the light theme: your apps as cards](docs/images/library-light.png)

![The page of an app in the dark theme, with an update downloading](docs/images/details-dark.png)

## Features

- **Every app, found on its own:** registry and Microsoft Store/MSIX apps, with icon, real size on disk, version, publisher, install date and last time you used it.
- **Cards or list**, search, filters and sorting; tabs for apps with updates and for **forgotten apps** (unused for 90 days, biggest first).
- **A page for each app** with Open, Update, Folder, Website (download page) and Uninstall. Apps that don't say where their program is (like Adobe's) open through their Start menu shortcut.
- **Updates with WinGet:** update everything or only the apps you mark; an update queue you can pause, reorder and retry; skip a version or never update an app.
- **Careful with big jumps:** "Update all" leaves out major version jumps and new branches of programming runtimes and databases (for example Python 3.12 → 3.13, PostgreSQL, Java, Node). Patch updates inside the same branch (Python 3.13.3 → 3.13.5) are included, because they usually fix security problems.
- **Clean uninstall:** finds leftover files and registry keys and moves them to a **quarantine** (kept 7 days by default) before deleting anything.
- **Safe points:** undo an uninstall or an update that went wrong. Windows restore points before batches.
- **Simulation mode:** shows what Drydock would remove without touching anything.
- **Extras:** Windows startup manager (enable/disable only), export and import your app list (`winget export` format), and desktop shortcuts kept after updates.
- **Side panel** with download speed and disk space; **Recent** (history) and **Downloads** (queue) at the bottom.
- Light theme (in the duck's colours) and dark theme, a short guided tour, and English, Spanish and Catalan.
- **Private:** no telemetry, no account. See [PRIVACY.md](PRIVACY.md).

## Download

Get the latest version from [Releases](https://github.com/Neko0770/drydock/releases) (Windows 10/11, x64 only for now):

- `Neko0770.Drydock-win-Setup.exe` installs Drydock for your user (no admin needed) and keeps it up to date.
- `Neko0770.Drydock-win-Portable.zip` runs without installing; it can also update itself.

The files are not code-signed yet, so Windows SmartScreen may warn you the first time ("More info" → "Run anyway").

### Antivirus warnings

Some antivirus programs (Norton, Avast…) may warn about or block Drydock. It is a new, unsigned app that does what
uninstallers do: it removes programs, moves files to a quarantine, edits registry keys and asks for administrator rights.
Those are false positives. If it happens to you:

- Download Drydock only from this repository's [Releases](https://github.com/Neko0770/drydock/releases).
- Report it to your antivirus as a false positive (Norton: [submit.norton.com](https://submit.norton.com)); this helps everyone.
- If you trust it, add an exception in your antivirus for `%LocalAppData%\Neko0770.Drydock`. Only do this for files you downloaded from here.

Drydock checks for new versions on start and every 12 hours. In Settings you choose whether it updates by itself;
mandatory updates (for example, security fixes) always install, when you close Drydock. It never restarts on its own.

## Use it with care

Drydock uninstalls programs and deletes files and registry keys. It asks before every dangerous action, protects system folders, keeps leftovers in quarantine and creates safe points so you can undo, but **it is provided "as is", without any warranty** (see sections 15 and 16 of the [license](LICENSE.txt)). Check what you select, and try **simulation mode** first if you are unsure.

Some actions need administrator rights (quarantining leftovers outside your user folder, machine-wide startup entries, precise last use, restore points). A small helper asks for them through the normal Windows UAC prompt and only accepts a closed list of operations, checking them again on its side.

## Feedback

Found a bug or have an idea? Use **Feedback** in the app or open an [issue](https://github.com/Neko0770/drydock/issues/new/choose). Drydock only fills in its version and your Windows version; you decide what else to share. If Drydock crashed, you can attach `%LocalAppData%\Drydock\crash.log` (check it first: it can contain folder names from your PC).

Security problems: please report them privately, see [SECURITY.md](SECURITY.md).

## Building from source

Requirements: Windows 10/11 and the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```cmd
git clone https://github.com/Neko0770/drydock.git
cd drydock
dotnet build
dotnet test
dotnet run --project src/Drydock.App
```

Publishing a release is explained in [docs/RELEASES.md](docs/RELEASES.md).

## Project structure

| Project | What it does |
|---|---|
| `src/Drydock.App` | Desktop UI (Avalonia, MVVM) |
| `src/Drydock.Core` | Models and rules, with no Windows APIs (tested without Windows) |
| `src/Drydock.Windows` | Talks to Windows: registry, MSIX, WinGet, quarantine on disk, Velopack… |
| `src/Drydock.Data` | Local storage (EF Core + SQLite, JSON files) |
| `src/Drydock.Elevator` | Small helper that runs the operations that need admin rights |
| `tests/` | Unit tests for Core, Data and Windows |

## License

Drydock is free software released under the [GNU General Public License v3.0](LICENSE.txt). It uses third-party components under their own licenses: see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Drydock is an independent project. It is not affiliated with or endorsed by Microsoft. Windows, Microsoft Store and WinGet are trademarks of their respective owners.

© 2026 Neko0770
