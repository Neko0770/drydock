# Privacy

Drydock has **no telemetry, no account and no servers**. Everything it reads stays on your PC.

## What Drydock reads (only on your PC)

- The list of installed apps: the Windows registry (`Uninstall` keys) and the Microsoft Store/MSIX packages.
- Sizes of app folders, and app icons.
- **Last time you used each app**, from what Windows already records: UserAssist and BAM (in the registry) and, only if you turn on "precise last use", the Prefetch folder (this one asks for administrator rights).
- Programs that start with Windows (Run keys and Startup folders).
- Leftovers of an uninstalled app: folders in Program Files, AppData and ProgramData, and registry keys.

## What Drydock stores (only on your PC)

In `%LocalAppData%\Drydock`: settings, the update queue and rules (`drydock.db`), the history, the quarantine and the safe points (copies of app settings and installers, deleted after the retention you choose), the apps you open from Drydock (for last use), and error logs (`winget-error.txt`, `crash.log`).

Uninstalling Drydock does not delete this folder, so the quarantine is not lost. You can delete it yourself.

## When Drydock connects to the internet

- **WinGet**, to look for app updates and download them, using the sources configured in WinGet (by default, Microsoft's).
- **GitHub**, to check whether there is a new version of Drydock and download it (GitHub Releases of this repository).
- **Your browser**, only when you click something: an app's website, release notes, or Feedback (which opens a GitHub issue form with Drydock's version and your Windows version filled in; nothing is sent until you submit it).

GitHub and Microsoft can see your IP address when Drydock connects to them, as with any download. Their own privacy policies apply.
