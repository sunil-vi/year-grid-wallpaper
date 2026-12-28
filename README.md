# Year Grid Wallpaper

A lightweight Windows desktop widget that displays a GitHub-style activity grid for the current year, live passing time (`HH:mm:ss`, year/month/day/hour progress bars), and manual daily activity ratings — rendered directly behind desktop icons with **zero disk writes per second**.

![Year Grid Wallpaper Preview](assets/social-preview.png)

## Features

- **Native C# widget (`YearGridWidget.exe`, ~188 KB)** built with .NET Framework 4.8 (`csc.exe`), no external dependencies or runtime installs, with embedded multi-size icon (`assets/year-grid.ico`).
- **Click-through behind desktop icons** on Windows 11 24H2+ (uses `WS_EX_LAYERED` inside `Progman` between `SHELLDLL_DefView` and `WorkerW`) with classic Windows 10/11 fallback, `SMTO_ABORTIFHUNG` shell handshake, debounced display-change handling, and auto re-attach on Explorer restart.
- **Low power, safe & non-intrusive:**
  - Persistent top-down 32bpp **`DIBSection` + raw Win32 `BitBlt`** with **single-`HRGN` batched partial repaints** (1 `WM_PAINT` per tick instead of 5; zero overdraw across the 365-cell grid).
  - Windows 11 Efficiency Mode (**EcoQoS**) + `Idle` priority; zero keyboard/mouse hooks, zero DLL injection, no admin elevation, and single per-user `HKCU\Software\Classes\AppUserModelId\YearGridWidget` key for toast titles.
  - Stops its timer on lock/suspend, skips painting during fullscreen apps/games **and** when covered by a maximized window (keeping 1-minute reminders and external file reloads active), and drops to `1m` updates on Battery Saver or `<20%` battery.
  - High-DPI aware across 100%–200% scaling with consistent dark-themed popups (`QuickRateForm` auto-drops `TopMost` when you switch to another app).
  - Cached popup rendering (`CalendarForm` grid bitmap + `StatsForm` year metrics) and shared app icon resource.
- **Honest activity visuals:**
  - Unlogged past days show as faint dull dark cells (`#12171e`) so **only logged days light up**.
  - Future days show clean subtle outlines (`#161b22` / `#2a313c`).
  - Live Today square with whole-cell tint, bottom-to-top fill, and clockwise rounded-rect border ring (optional **Live Fill on Rated Today** adds a crisp waterline even after Today is rated).
  - Bold `HH:mm:ss` clock, rounded year progress bar (`F2`%), and live Month / Today / Hour countdowns.
- **Manual daily activity ratings & journal (tray menu & popups):**
  - **Quick Rate & Note popup** (tray menu or **`Ctrl+Alt+Y`** global hotkey on a dedicated `HWND_MESSAGE` window, with automatic fallback to `Win+Alt+Y` / `Ctrl+Shift+Y`) to rate any day and attach multiline notes without opening Notepad. Supports `0`–`4` / `R` (`Alt+key` while typing notes), `Ctrl+Enter` to save, and `Esc` to close.
  - **Interactive Calendar & History viewer** to browse previous years, spot noted days (corner dot indicator), hover for details, and click any day to backfill ratings and notes inline.
  - **Stats & Year in Review popup** showing current & longest streaks (year + all-time across year boundaries), monthly average trend bars, rating distribution (`Rest`, `0`–`4`), strongest/weakest weekday, and year-over-year comparison.
  - Rate `Today`, `Yesterday`, or `Last 7 Days` (`4 · Peak`, `3 · Deep`, `2 · Good`, `1 · Low`, `0 · Missed`, or `Rest / Off` which preserves streaks).
  - Unrated amber dot badge on the tray icon + **customizable reminders** (multiple `HH:mm` times, 15-minute fire windows with fired slots persisted across restarts, snooze duration & daily limit, and Windows toast notifications with `Rest`/`0`–`4` dropdown + quick-rate buttons and tray balloon fallback).
  - Live streak and yearly average shown right under the grid.
  - Stored locally in `activity.json` using proper .NET JSON serialization (`JavaScriptSerializer` + RFC 8259 writer: multiline notes, tabs, quotes, unicode/emoji, and unknown future fields preserved; auto-reloads when edited).
- **Backup, Multi-Device 3-Way Merge & Restore (tray menu):**
  - **Cloud folder** (Google Drive / OneDrive / local folder) with monthly snapshots under `year-grid-snapshots\` and safe merge check before overwriting.
  - **Private GitHub backup repo** (uses your existing Git Credential Manager, non-interactive, refuses to point at the app repo itself) with **3-way merge** against `HEAD:activity.json`, non-destructive **`git pull --rebase --autostash`**, automatic `rebase --abort` on conflict, async timeout-safe subprocess pipes, and one-shot retry on push races.
  - **Date-by-date Merge & Conflict Resolution dialog** on restore, import, or remote sync conflicts (pick `Local` or `Incoming` per conflicting day, bulk buttons, or `Replace All`).
  - **Local JSON Export / Import**.
  - Every restore or auto-merge validates JSON and saves a safety copy under `output\backups\` first (auto-pruned to keep the latest **20** snapshots).

## Build & Install

```powershell
# Compile YearGridWidget.exe using built-in .NET Framework 4.8 csc.exe
.\build.ps1

# Register Task Scheduler auto-start (AtLogOn) and launch immediately
.\Install-AutoStart.ps1
```

To remove auto-start and stop the widget:

```powershell
.\Uninstall-AutoStart.ps1
```

## Task Scheduler (Manual Setup & Management)

`.\Install-AutoStart.ps1` creates this automatically, or you can set up and manage it manually in Windows Task Scheduler.

### Manual GUI Setup (`taskschd.msc`)

1. Press **`Win + R`**, type `taskschd.msc`, and press Enter.
2. Click **Create Task…** *(not "Create Basic Task", so you can set battery and restart options)*.
3. **General** tab:
   - Name: `YearGridWidget`
   - Select **Run only when user is logged on** *(required so the desktop window & tray icon are visible)*.
   - Leave **Run with highest privileges** unchecked.
4. **Triggers** tab → **New…**:
   - Begin the task: **At log on** → **Specific user** (your account).
   - *(Optional)* Add a second trigger: **On workstation unlock** if you want Windows to ensure it's running after every unlock.
5. **Actions** tab → **New…**:
   - Action: **Start a program**
   - Program/script: `D:\Projects\year-grid-wallpaper\YearGridWidget.exe`
   - Start in *(important)*: `D:\Projects\year-grid-wallpaper`
6. **Conditions** tab:
   - Uncheck **Start the task only if the computer is on AC power**.
   - Uncheck **Stop if the computer switches to battery power**.
7. **Settings** tab:
   - Check **Allow task to be run on demand**.
   - Uncheck **Stop the task if it runs longer than…** *(keeps it running continuously)*.
   - Check **If the task fails, restart every:** `1 minute`, up to `3` times.
   - If the task is already running: **Do not start a new instance**.
8. Click **OK**, then right-click **YearGridWidget** → **Run**.

### Manual PowerShell Commands

```powershell
# Check status
Get-ScheduledTask -TaskName "YearGridWidget" | Select-Object TaskName, State
Get-Process -Name "YearGridWidget" -ErrorAction SilentlyContinue

# Start / stop manually
Start-ScheduledTask -TaskName "YearGridWidget"
Stop-ScheduledTask -TaskName "YearGridWidget"

# Temporarily disable / re-enable auto-start
Disable-ScheduledTask -TaskName "YearGridWidget"
Enable-ScheduledTask -TaskName "YearGridWidget"

# Remove the task completely
Unregister-ScheduledTask -TaskName "YearGridWidget" -Confirm:$false

# Rebuild safely (stop first so YearGridWidget.exe isn't locked)
Stop-ScheduledTask -TaskName "YearGridWidget"
Get-Process -Name "YearGridWidget" -ErrorAction SilentlyContinue | Stop-Process -Force
.\build.ps1
Start-ScheduledTask -TaskName "YearGridWidget"
```

### Troubleshooting

- **Widget not visible behind icons:** right-click the green tray icon → **Re-attach Behind Icons**, or stop and start the task.
- **Cannot overwrite `YearGridWidget.exe` during rebuild:** stop the task and process first (see rebuild snippet above).
- **Avoid duplicate auto-start:** if using Task Scheduler, don't also leave a shortcut in `shell:startup` (`YearGridWidget.lnk` or legacy `YearGridWallpaper.lnk`). The tray menu's **Start with Windows** toggle automatically enables/disables the `YearGridWidget` Scheduled Task when it exists instead of creating a duplicate shortcut.

## Tray Menu

Right-click the green grid icon in the Windows system tray to:
- **Quick Rate & Note… (`Ctrl+Alt+Y`)**, **Calendar & History…**, or **Stats & Year in Review…** *(menu displays the active fallback shortcut if `Ctrl+Alt+Y` is already claimed by another app)*
- Log **Today**, **Yesterday**, or **Last 7 Days** (each with **Add / Edit Note…**)
- Toggle **Live Fill on Rated Today**
- Configure **Reminders** (enabled toggle, snooze, multiple `HH:mm` times, Windows toast quick-rate buttons, test notification) or open **`activity.json`**
- Configure **Backup & Restore** (Cloud Folder, private GitHub repo, Sync Now, Resolve Sync Conflict, Merge/Restore, Export/Import)
- Switch update mode: **Auto (1s / Eco on battery)**, **Live (1s)**, **Eco (1m)**, or **Paused** *(double-click icon to toggle pause)*
- **Re-attach Behind Icons**, **Start with Windows**, **Open Folder**, or **Exit**

## CLI Options

```powershell
.\YearGridWidget.exe --preview .\output\preview.png --simulate "2026-12-26 22:00:00"
.\YearGridWidget.exe --preview .\output\preview.png --activity .\activity.json
.\YearGridWidget.exe --preview .\output\preview.png --activity .\activity.json --show-today-progress
.\YearGridWidget.exe --preview .\output\preview.png --activity .\activity.json --hide-today-progress
.\YearGridWidget.exe --no-attach
```

## Project Structure

- `src/YearGridWidget.cs` — core Win32 host, `DIBSection` / `BitBlt` renderer, `ActivityStore` JSON engine, 3-way merge & `BackupManager`, `HotkeyMessageWindow`, and tray app
- `src/Popups.cs` — High-DPI dark popups (`QuickRateForm`, `CalendarForm`, `StatsForm`, `RemindersForm`, `MergeConflictForm`)
- `src/UiTheme.cs` — shared palette, DPI scaling helpers, custom dark controls, shared app icon, and `ReminderScheduler`
- `src/ToastHelper.cs` — optional WinRT toast notifications with quick-rate buttons (auto-enabled by `build.ps1` when Windows WinMetadata is present, with tray balloon fallback)
- `assets/year-grid.ico` — multi-size executable icon (16–256 px)
- `assets/social-preview.png` — `1280×640` GitHub social preview / README banner (generated from synthetic sample data)

## Data Files (gitignored)

- `activity.json` — daily ratings (`{ "YYYY-MM-DD": 3 }` or `{ "YYYY-MM-DD": { "level": 3, "note": "..." } }`)
- `settings.ini` — reminders (`nudge`, `reminderTimes`, `firedReminders`, `snoozeMinutes`, `maxSnoozes`, `toastActionsEnabled`), `showTodayProgressWhenRated`, `autoBackup`, and configured backup targets
- `output/` — legacy PNG output and restore safety backups (`output\backups\`, latest 20 kept)

## Legacy PowerShell Scripts

`Generate-YearGrid.ps1`, `Watch-YearGrid.ps1`, and `Start-Silent.vbs` remain in the repo as a standalone static-PNG alternative.
