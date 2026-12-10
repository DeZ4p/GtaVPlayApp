<!-- ═══════════════════════════════════════════════════════════════
     File        : README.md (.md)
     Description : Project landing page — GTA V "Error Code 0" system-date launcher for Windows.
     Author      : DeZ4p
     Telegram    : https://t.me/DeZ4p
     GitHub      : https://github.com/DeZ4p
     Email       : babak.inj3ct0r@gmail.com
     ═══════════════════════════════════════════════════════════════ -->

<div align="center">

<img src="docs/banner.png" alt="GTA V Play App — one-click fix for GTA V Error Code 0 on Windows" width="100%">

**The system-date launcher for GTA V.** It sets the clock the game expects, keeps it pinned for
the whole session, and puts your real date back the moment the game exits — safely, even if
something crashes mid-session.

[![Release](https://img.shields.io/badge/release-v1.0.0-38BDF8?style=flat-square)](https://github.com/DeZ4p/GtaVPlayApp/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011%20x64-8B5CF6?style=flat-square)](#requirements)
[![Stack](https://img.shields.io/badge/.NET-10%20%C2%B7%20WPF-A183FA?style=flat-square)](#technology)
[![Language](https://img.shields.io/badge/UI-English%20%2B%20%D9%81%D8%A7%D8%B1%D8%B3%DB%8C-4FDD9F?style=flat-square)](#languages)
[![License](https://img.shields.io/badge/license-MIT-F5B301?style=flat-square)](LICENSE)

[**⬇ Download**](https://github.com/DeZ4p/GtaVPlayApp/releases/latest) ·
[**🧰 Troubleshooting**](docs/TROUBLESHOOTING.md) ·
[**🐞 Report an error**](https://github.com/DeZ4p/GtaVPlayApp/issues/new/choose)

</div>

---

## The problem

Some GTA V installs refuse to start unless the Windows system clock sits at a specific point in
time. When it doesn't, the result is always the same three sentences:

> **"Error Code 0."** — **"The game opens and closes."** — **"It gets stuck on the loading screen."**

The community workaround has always been a batch file: `date 10-18-2017` → start `PlayGTAV.exe` →
put the date back. It breaks the moment anything goes wrong — a crash, a Task Manager kill, a
reboot — and leaves you with a wrong clock and no idea why.

**GTA V Play App turns that fragile script into a proper, monitored, crash-safe application.**

<div align="center">
<img src="docs/screenshot.png" alt="GTA V Play App — dashboard with live system date, target date, game status and session statistics" width="100%">
</div>

## The fix, in three steps

1. **Install** [`GtaVPlayApp-Setup-1.0.0.exe`](https://github.com/DeZ4p/GtaVPlayApp/releases/latest) — or unzip the portable build and run the exe.
2. **Point it** at `…\Grand Theft Auto V\PlayGTAV.exe`.
3. **Press Launch game** and accept the UAC prompt once.

Everything else is automatic: the clock is set, the game is watched every 500 ms, and your real
date comes back within ~2 seconds of the game closing.

---

## How it works

```text
        ┌──────────────┐   1. snapshot the exact clock state (written to disk first)
        │  Launch game │   2. stop w32time
        └──────┬───────┘   3. set the target date
               │           4. start PlayGTAV.exe
               ▼           5. watch GTA5 / PlayGTAV every 500 ms
     ┌─────────────────┐   6. game exits → restore date → start w32time
     │  Watch session  │   7. w32tm /resync /force  → your clock is correct again
     └────────┬────────┘
              ▼
   ┌────────────────────┐  crash at any point? The snapshot is already on disk —
   │  Restore & resync  │  the next start repairs the clock automatically.
   └────────────────────┘
```

| Stage | What actually happens |
|---|---|
| **Before the clock is touched** | A `restore-state.json` snapshot is written to `%LOCALAPPDATA%\GtaVPlayApp` — the app can die at any moment from here on and the clock is still recoverable |
| **Setting the date** | `w32time` is stopped so Windows cannot re-sync underneath the session, then the target date is applied |
| **Watching** | `PlayGTAV` + `GTA5` are polled every 500 ms, with a 30 s startup grace and a 1.5 s absent threshold, so a slow loading screen is never mistaken for a crash |
| **Restoring** | The original `w32time\Start` value is written back, the service is started, and `w32tm /resync /force` pulls the real time from NTP |

## Features

<table>
<tr><td width="50%" valign="top">

**Launch & safety**
- One-click launch: date → game → watch → restore
- Crash-safe snapshot written *before* any change
- Startup health check repairs an interrupted restore
- Rollback if the game fails to start
- Manual **Restore now** at any moment
- Elevated manifest only where it is required

**Insight**
- Play-time charts: **7 d · 30 d · 90 d · 9 months · 1 year · 2 years**
- Switch the metric: **time / sessions / daily average**
- Trend sparkline + 12-week activity heatmap
- Completion ring, streaks, longest and shortest session
- 20-session history with outcomes
- Copy or export the full activity log

</td><td width="50%" valign="top">

**Experience**
- Bilingual **English / فارسی** — instant switch, full RTL, Persian digits
- Dark and light themes, both hand-designed
- Ambient-gradient canvas, flat cards, one accent hue per section
- Stays on screen while the game opens (waiting banner), never a silent tray hide
- Global hotkey `Ctrl+Alt+L`
- Tray menu: show, restore, exit

**Platform**
- .NET 10 + WPF, single self-contained executable
- Per-user install, no admin needed to install
- Add/Remove Programs entry + uninstaller
- Portable build — no .NET installation required
- All data local: `%LOCALAPPDATA%\GtaVPlayApp`

</td></tr>
</table>

## Safety guarantees

| Guarantee | How it is enforced |
|---|---|
| The clock is never left wrong | Snapshot before mutation + startup health check + rollback on failure |
| No game file is touched | The app only calls Win32 time APIs and `Process.Start` — nothing else |
| No silent failures | Every step is logged; a crash before any window exists is written to `startup-error.log` |
| No data leaves the machine | No network calls, no telemetry, no accounts |
| Root is used narrowly | The date change needs elevation; nothing else in the app does |

## Technology

| Layer | Choice |
|---|---|
| Language / runtime | C# 13, .NET 10 (LTS) |
| UI | WPF — custom chrome, design-token themes, MVVM |
| Architecture | UI → ViewModel → Core services (time, watcher, state store, history, localization) |
| Packaging | `dotnet publish` (single file, self-contained) + NSIS 3 installer |
| Tests / audits | binding audit, XAML layout audit, mental trace of every state |

## Requirements

- **Windows 10 or 11 (x64)**
- Administrator rights (UAC) — required to change the system date
- Nothing else: the release build is self-contained

## Install

| Artifact | Use it when |
|---|---|
| `GtaVPlayApp-Setup-1.0.0.exe` | You want Start Menu / Desktop shortcuts, Add/Remove Programs and a clean uninstaller |
| `GtaVPlayApp-v1.0.0-portable.zip` | You want zero installation — extract anywhere and run `GtaVPlayApp.exe` |
| `GtaVPlayApp-v1.0.0-source.zip` | You want to build it yourself |

> SmartScreen may warn because the binaries are not code-signed: **More info → Run anyway**.

## Build from source

```bash
git clone https://github.com/DeZ4p/GtaVPlayApp.git
cd GtaVPlayApp

dotnet build -c Release

# self-contained single file (what the releases ship)
dotnet publish -c Release -r win-x64 --self-contained \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o publish-sc

# installer (NSIS 3)
makensis -DAPP_ICON="$PWD/app.ico" -DPUBLISH_DIR="$PWD/publish-sc" \
         -DOUTFILE="$PWD/installer/GtaVPlayApp-Setup-1.0.0.exe" installer/setup.nsi
```

> `IncludeNativeLibrariesForSelfExtract=true` is not optional: without it five native WPF
> libraries stay outside the executable and a portable copy will not start.

## Project structure

```text
GtaVPlayApp/
├─ MainWindow.xaml(.cs)     shell: custom titlebar, icon rail, pages, tray, hotkey
├─ Controls/                PanelHeaderBar — one unified card header
├─ ViewModels/              MainViewModel: state, commands, charts, history
├─ Core/                    time service · process watcher · settings · localization · state store
├─ Themes/                  dark + light design tokens
├─ Assets/                  artwork, Inter + Estedad/Vazirmatn fonts, icon
├─ installer/setup.nsi      NSIS installer script
├─ docs/                    troubleshooting, publishing kit, banner, screenshots
└─ tools/                   binding + XAML layout audits
```

## FAQ

<details><summary><b>Does it work with my copy of the game?</b></summary>

It only moves the Windows clock — no game files, saves or launchers are modified. It targets the
"wrong date" launch failure. For other failures (missing DLLs, GPU driver, antivirus quarantine)
see [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md).
</details>

<details><summary><b>Does it enable online play?</b></summary>

No. It sets a date; online services are not part of this tool and are not affected by it. It is
built for offline / single-player sessions.
</details>

<details><summary><b>My clock is wrong after a crash. What now?</b></summary>

Start the app once. The startup health check finds the pending snapshot and restores the original
clock and the `w32time` start value automatically. The dashboard warns while the date is still off.
</details>

<details><summary><b>Is my data sent anywhere?</b></summary>

Never. No network calls, no telemetry. Settings, history and logs live in
`%LOCALAPPDATA%\GtaVPlayApp`.
</details>

<details><summary><b>چرا فارسی نیست؟ / How do I switch to Persian?</b></summary>

یک کلیک در نوار کناری (یا صفحۀ Settings) کل رابط را فارسی و راست‌به‌چپ می‌کند — با رقم فارسی و
برچسب‌های دوزبانه همین‌جا. انتخاب شما ذخیره می‌شود.
</details>

## Documentation

| File | Contents |
|---|---|
| [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | Symptom → cause → fix for every known failure |
| [docs/SEO-KEYWORDS.md](docs/SEO-KEYWORDS.md) | Repository description, topics, release notes |
| [docs/GITHUB-PUBLISH.md](docs/GITHUB-PUBLISH.md) | How this project is published and kept findable |
| [docs/GITHUB-UPLOAD-GUIDE-fa.md](docs/GITHUB-UPLOAD-GUIDE-fa.md) | راهنمای کامل فارسی انتشار روی گیت‌هاب |
| [CHANGELOG.md](CHANGELOG.md) | Version history |

## Roadmap

- [ ] Scheduled restore reminder if the app is force-quit during a session
- [ ] Multiple game profiles (different targets for different installs)
- [ ] One-click diagnostic bundle for issue reports
- [ ] Auto-update check (opt-in, signed)

## Contributing

Issues and pull requests are welcome — especially reports with the exact error text and the
diagnostics bundle (Settings → **Copy diagnostics**). Keep changes focused and match the existing
architecture: UI → ViewModel → Core, English code and comments.

## License

MIT — see [LICENSE](LICENSE).

<div align="center">

**DeZ4p** · [t.me/DeZ4p](https://t.me/DeZ4p) · [github.com/DeZ4p](https://github.com/DeZ4p) · babak.inj3ct0r@gmail.com

</div>
