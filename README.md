# Year Grid Wallpaper

A lightweight Windows desktop widget that displays a GitHub-style activity grid for the current year, live passing time (`HH:mm:ss`, year/month/day/hour progress bars), and manual daily activity ratings — rendered directly behind desktop icons with **zero disk writes per second**.

![Year Grid Wallpaper Preview](assets/social-preview.png)

## Features

- **Native C# widget (`YearGridWidget.exe`, ~65 KB)** built with .NET Framework 4.8 (`csc.exe`), no external dependencies or runtime installs.
- **Click-through behind desktop icons** on Windows 11 24H2+ (uses `WS_EX_LAYERED` inside `Progman` between `SHELLDLL_DefView` and `WorkerW`) with classic Windows 10/11 fallback and auto re-attach on Explorer restart.
- **Low power & memory:**
  - Cached daily base canvas (`Format24bppRgb`), dirty-rect partial repaints only.
  - Windows 11 Efficiency Mode (**EcoQoS**) + `Idle` priority.
  - Stops its timer on lock/suspend, skips painting during fullscreen apps/games, and drops to `1m` updates on Battery Saver or `<20%` battery.
- **Honest activity visuals:**
  - Unlogged past days show as faint dull dark cells (`#12171e`) so **only logged days light up**.
  - Future days show clean subtle outlines (`#161b22` / `#2a313c`).
  - Live Today square with whole-cell tint, bottom-to-top fill, and clockwise rounded-rect border ring.
  - Bold `HH:mm:ss` clock, 6-decimal year progress bar, and live Month / Today / Hour countdowns.
- **Manual daily activity ratings & journal (tray menu & popups):**
  - **Quick Rate & Note popup** (tray menu or **`Ctrl+Alt+Y`** global hotkey, with fallback to `Win+Alt+Y` / `Ctrl+Shift+Y`) to rate any day and attach multiline notes without opening Notepad.
  - **Interactive Calendar & History viewer** to browse previous years, spot noted days, hover for details, and click any day to backfill ratings and notes.
  - **Stats & Year in Review popup** showing current & longest streaks, monthly average trend bars, rating distribution (`Rest`, `0`–`4`), strongest/weakest weekday, and year-over-year comparison.
  - Rate `Today`, `Yesterday`, or `Last 7 Days` (`4 · Peak`, `3 · Deep`, `2 · Good`, `1 · Low`, `0 · Missed`, or `Rest / Off` which preserves streaks).
  - Toggleable **Live Fill on Rated Today** keeps bottom-to-top day progress and a crisp waterline visible even after Today has been rated.
  - Unrated amber dot badge on the tray icon + **customizable reminders** (multiple `HH:mm` times, snooze duration & daily limit, and Windows toast notifications with quick-rate buttons plus tray balloon fallback).
  - Live streak and yearly average shown right under the grid.
  - Stored locally in `activity.json` using proper .NET JSON serialization (multiline notes, unicode, and unknown future fields preserved; auto-reloads when edited).
- **Backup, Multi-Device Merge & Restore (tray menu):**
  - **Cloud folder** (Google Drive / OneDrive / local folder) with monthly snapshots under `year-grid-snapshots\` and safe merge check before overwriting.
  - **Private GitHub backup repo** (uses your existing Git Credential Manager, non-interactive, refuses to point at the app repo itself) with non-destructive **`git pull --rebase --autostash`**, automatic `rebase --abort` on conflict, and one-shot retry on push races.
  - **Date-by-date Merge & Conflict Resolution dialog** on restore, import, or remote sync conflicts (pick `Local` or `Incoming` per conflicting day, or `Replace All`).
  - **Local JSON Export / Import**.
  - Every restore or auto-merge validates JSON and saves a safety copy under `output\backups\` first.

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
- **Avoid duplicate auto-start:** if using Task Scheduler, don't also leave a shortcut in `shell:startup` (`YearGridWidget.lnk` or legacy `YearGridWallpaper.lnk`).

## Tray Menu

Right-click the green grid icon in the Windows system tray to:
- **Quick Rate & Note… (`Ctrl+Alt+Y`)**, **Calendar & History…**, or **Stats & Year in Review…**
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
.\YearGridWidget.exe --preview .\output\preview.png --activity .\activity.json --hide-today-progress
.\YearGridWidget.exe --no-attach
```

## Data Files (gitignored)

- `activity.json` — daily ratings (`{ "YYYY-MM-DD": 3 }` or `{ "YYYY-MM-DD": { "level": 3, "note": "..." } }`)
- `settings.ini` — nudge, auto-backup flag, and configured backup targets
- `output/` — legacy PNG output and restore safety backups

## Legacy PowerShell Scripts

`Generate-YearGrid.ps1`, `Watch-YearGrid.ps1`, and `Start-Silent.vbs` remain in the repo as a standalone static-PNG alternative.
