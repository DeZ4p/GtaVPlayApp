<!-- ═══════════════════════════════════════════════════════════════
     File        : README.md (.md)
     Description : Project landing page — fixes GTA V "Error Code 0" (wrong system date) on Windows.
     Author      : DeZ4p
     Telegram    : https://t.me/DeZ4p
     GitHub      : https://github.com/DeZ4p
     Email       : babak.inj3ct0r@gmail.com
     ═══════════════════════════════════════════════════════════════ -->

# GTA V Play App — fix GTA V “Error Code 0” (wrong system date) on Windows · offline / story mode

> **GTA 5 opens and closes. GTA V says Error Code 0. The game never reaches the main menu.
> Your Windows system clock is the reason — this one-click launcher fixes it, keeps the clock
> pinned while you play, and puts your real date back the second the game exits.**
>
> Built for **offline / single-player** installs. It touches nothing but the Windows clock — no
> game files, no launcher patches, and **it does not enable or affect online play in any way**.

**Version 1.0.0** · Windows 10/11 x64 · .NET 10 + WPF · English + فارسی (RTL) · MIT

[⬇ Download the installer](https://github.com/DeZ4p/GtaVPlayApp/releases/latest) ·
[🧰 Troubleshooting](docs/TROUBLESHOOTING.md) ·
[🐞 Open an issue](https://github.com/DeZ4p/GtaVPlayApp/issues/new/choose)

---

## Is this your problem? (find yourself here)

If any of these lines describes what you typed into Google, you are on the right page:

| You are searching for | What is really happening |
|---|---|
| **GTA V error code 0** / **GTA 5 Error Code 0 fix** | The game refuses to start because the system date is not the one it expects |
| **GTA 5 won’t launch** / **GTA V opens then closes instantly** | The launcher checks the clock before the game window appears |
| **GTA 5 stuck on the loading screen** / **crash on the first splash** | The clock check fails before the story-mode session starts |
| **GTA 5 date error** / **change system date before playing GTA 5** | The classic `date 10-18-2017` batch-file workaround |
| **`date 10-18-2017` bat file not working** | The batch file cannot survive a crash, a kill, or a reboot |
| **GTA 5 تاریخ** · **ارور کد ۰ جی تی ای ۵** · **خطای تاریخ GTA V** | همان مشکل: ساعت ویندوز با تاریخ مورد انتظار بازی هم‌خوان نیست |
| **جی تی ای ۵ باز نمی‌شود** · **بازی GTA 5 اجرا نمی‌شود تاریخ** | قبل از بالا آمدن بازی، تاریخ سیستم باید اصلاح شود |
| **فایل bat تاریخ GTA 5** · **تنظیم تاریخ برای جی تی ای** | همان روش قدیمی که با یک کرش یا ری‌استارت، ساعت شما را خراب می‌گذارد |

## The 30-second fix

1. **Install** `GtaVPlayApp-Setup-1.0.0.exe` (or unzip the portable build and run the exe).
2. Point it at your game folder — `…\Grand Theft Auto V\PlayGTAV.exe` (auto-detected when possible).
3. Press **Launch game**. The app disables time sync, sets the date to `2017-10-18`, starts the
   game, watches it, and **restores your real clock within ~2 seconds of the game closing** —
   even if the game is killed from Task Manager.

Windows asks for administrator rights exactly once: changing the system date requires it. Nothing
is installed as a service, nothing runs at boot unless you turn it on, and no account or key is
needed.

## Why not the old `.bat` file?

| The classic `date 10-18-2017` batch file | This app |
|---|---|
| Freezes your clock even if the game crashes | Restores the exact original clock state, always |
| Leaves the wrong date after a reboot or a kill | Writes a crash-safe snapshot **before** touching the clock; repairs it on next start |
| No idea whether the game is actually running | Polls the process every 500 ms and shows live status |
| Re-syncs nothing — your clock stays wrong | Restores the `w32time` start value **and** forces an NTP resync |
| One language, no UI, no logs | Bilingual EN/FA with RTL, activity log, session history, statistics |

## Features

| Area | Details |
|------|---------|
| Launch flow | Disable `w32time` → set the game date (default `2017-10-18`, editable) → start `PlayGTAV.exe` |
| Watching | Polls `GTA5` + `PlayGTAV` every **500 ms**, 30 s grace, **1.5 s absent-threshold** |
| Restore | Exact `w32time\Start` value → service start → `w32tm /resync /force` |
| Recovery | Snapshot in `%LOCALAPPDATA%\GtaVPlayApp\restore-state.json`; startup health check; rollback on failure |
| Charts | Play time over **7 days · 30 days · 90 days · 9 months · 1 year · 2 years**, by time / session count / daily average, plus trend sparkline and a 12-week heatmap |
| Window | Stays visible while the game opens (a waiting banner, never a silent tray hide); auto-tray only after the game window is actually up |
| Language | English default, **Persian** one click — the whole UI flips instantly, including every old log line |
| History | Last 20 sessions with duration and outcome (`history.json`) |
| Extras | Global **Ctrl+Alt+L** hotkey, start with Windows, dark/light theme, portable build, uninstaller |

## Downloads

| Artifact | What it is |
|----------|------------|
| `GtaVPlayApp-Setup-1.0.0.exe` | Installer: Start Menu + optional Desktop shortcut, **Add/Remove Programs** entry, full uninstaller |
| `GtaVPlayApp-v1.0.0-portable.zip` | Portable — extract anywhere, run `GtaVPlayApp.exe`, no .NET installation needed |
| `GtaVPlayApp-v1.0.0-source.zip` | Complete source tree of this release |

## Requirements

- Windows 10 or 11 (x64)
- Administrator rights (UAC) — required to change the system date

## Build from source

```bash
# 1) compile
dotnet build -c Release

# 2) self-contained single file (what the releases ship)
dotnet publish -c Release -r win-x64 --self-contained \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o publish-sc

# 3) installer (NSIS 3)
makensis -DAPP_ICON="$PWD/app.ico" -DPUBLISH_DIR="$PWD/publish-sc" \
         -DOUTFILE="$PWD/installer/GtaVPlayApp-Setup-1.0.0.exe" installer/setup.nsi
```

## Project layout

```
GtaVPlayApp/
├─ MainWindow.xaml(.cs)     shell: titlebar, rail, pages, tray, hotkey
├─ Controls/                PanelHeaderBar (unified card header)
├─ ViewModels/              MainViewModel — state, commands, charts
├─ Core/                    date service, process watcher, settings, localization, history
├─ Themes/                  dark + light token dictionaries
├─ Assets/                  images, fonts (Inter + Estedad/Vazirmatn), icon
├─ installer/setup.nsi      NSIS installer script
└─ tools/                   binding + XAML layout audits
```

## FAQ

**Does it work with my install?**
It only moves the Windows clock — it never touches game files, saves or launchers. It is built for
the “wrong date” offline launch failure; if your game fails for another reason (missing DLLs, GPU
driver, antivirus quarantine), see [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md).

**Does it make online play work?**
No. It only sets a date. Online services are not part of this tool and are not affected by it.

**My clock stays wrong after a crash.**
Start the app once: the startup health check detects the leftover snapshot and restores the
original clock automatically.

**Is my date sent anywhere?**
No. Nothing leaves your machine; settings live in `%LOCALAPPDATA%\GtaVPlayApp`.

**Persian UI?**
Yes — one click in the sidebar, and the whole window flips to RTL with Persian digits. Old log
lines re-render in the new language too.

## License

MIT — see [LICENSE](LICENSE).

---

**DeZ4p** · [t.me/DeZ4p](https://t.me/DeZ4p) · [github.com/DeZ4p](https://github.com/DeZ4p) · babak.inj3ct0r@gmail.com
