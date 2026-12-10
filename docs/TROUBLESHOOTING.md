<!-- ═══════════════════════════════════════════════════════════════
     File        : TROUBLESHOOTING.md (.md)
     Description : Symptom → cause → fix table for every known GTA V launch failure this app targets.
     Author      : DeZ4p
     Telegram    : https://t.me/DeZ4p
     GitHub      : https://github.com/DeZ4p
     Email       : babak.inj3ct0r@gmail.com
     ═══════════════════════════════════════════════════════════════ -->

# Troubleshooting — GTA V launch & date errors

Find the sentence that matches your screen, then apply the fix.

## 1. The game closes instantly / Error Code 0

**Symptoms:** *GTA V opens and closes*, *error code 0*, *the launcher flashes and disappears*,
*جی تی ای ۵ باز نمی‌شود*.

**Cause:** the expected system date is not active when `PlayGTAV.exe` starts.

**Fix:**
1. Open GTA V Play App → set the game path to `…\Grand Theft Auto V\PlayGTAV.exe`.
2. Press **Launch game** and accept the UAC prompt.
3. Leave the app open until the status pill reads **Game running** — the window deliberately stays
   on screen while the game boots.

If it still fails, check that automatic time sync is really off: the app shows the current
`w32time` state on the dashboard.

## 2. The game hangs on the loading screen and never reaches the menu

**Symptoms:** *stuck at loading*, *infinite loading screen*, *the splash stays then closes*,
*روی صفحهٔ لودینگ گیر می‌کند*.

**Cause:** the date check runs again when the story-mode session initialises — if the clock was
restored too early (for example someone pressed **Restore now**), the session dies.

**Fix:** launch through the app and leave it alone until the status pill says **Game running**.
While the process lives the date stays pinned; do not press **Restore now** during a session.

> This tool works with offline, single-player installs. It does not touch online services.

## 3. My real date is wrong after a crash / reboot

**Fix:** start the app once. The startup health check finds the pending snapshot in
`%LOCALAPPDATA%\GtaVPlayApp\restore-state.json` and restores the original clock and the
`w32time` start value. The dashboard also shows a warning while the date is still wrong.

## 4. “Access denied” when the app tries to set the date

**Cause:** the process is not elevated.

**Fix:** close it and start again — the manifest requests administrator rights. If a policy blocks
UAC, run it from an account that can change the clock.

## 5. The window disappeared when the game started

That is the opt-in **auto-tray** behaviour, and it only fires **3.5 seconds after the game window
is actually detected** — the launcher never hides while it is still opening the game. Bring it back
with the tray icon or **Ctrl+Alt+L**. You can turn auto-tray off in Settings.

## 6. The game path is wrong / the game moved

Settings → **Browse**, pick `PlayGTAV.exe`, then **Save**. The path is stored in `settings.json`
and reused for every launch.

## 7. Antivirus flags the installer

The installer is NSIS-built and unsigned (no code-signing certificate). If SmartScreen warns,
choose **More info → Run anyway**, or use the portable zip. You can always build from source with
the commands in the README and compare hashes.

## Still stuck?

Open an issue with the **Launcher diagnostics** output: Settings → **Copy diagnostics**, then paste
it into the form. It contains paths, versions and the last log lines — never your personal files.
