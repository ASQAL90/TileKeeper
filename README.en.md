# TileKeeper

[Bahasa Indonesia](README.md) · **English**

[![Latest release](https://img.shields.io/github/v/release/asqal90/TileKeeper?label=latest%20release)](https://github.com/asqal90/TileKeeper/releases/latest)
[![Download](https://img.shields.io/badge/download-Windows-0078D6?logo=windows&logoColor=white)](https://asqal90.github.io/TileKeeper/en/#pasang)
[![App package downloads](https://img.shields.io/endpoint?url=https://raw.githubusercontent.com/ASQAL90/TileKeeper/badges/app-downloads-en.json&cacheSeconds=3600)](https://github.com/asqal90/TileKeeper/releases)
[![Website](https://img.shields.io/badge/website-asqal90.github.io%2FTileKeeper-2ea44f)](https://asqal90.github.io/TileKeeper/)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows&logoColor=white)](https://github.com/asqal90/TileKeeper/releases)

A Windows tray app that remembers which windows should keep running and where they belong on your monitors — and keeps them that way. Useful if you watch dashboards all day and are tired of rearranging apps after every reconnect.

## Why I built this

I work in monitoring, including watching SCADA, and I open my monitoring apps over VNC and RDP. Every time a connection drops and reconnects, I have to reopen every app and rearrange them on screen. Repetitive and boring.

The first idea was simple. I wanted an app that periodically checks Task Manager for whether the apps that should stay up are still running. If one is gone, start it again. It also periodically checks whether the app, shortcut, VNC, or RDP window is still in its assigned position or cell.

The screen mapping concept is to split a monitor into cells, then work out the center coordinates (or z-index), x/y coordinates, and width and height. Once it knows where a window should be, TileKeeper redraws the outer form of that window — stripping the border, removing the title bar, and so on.

Simple enough, but very useful for my daily work.

It also remembers which monitor and column every window belongs in. Up to 9 cells (3×3) per screen and up to 4 screens. The 3- and 4-screen configurations have been tested with a virtual display driver simulating up to four physical monitors at once.

## How it works

- **Keep Running**: a list of apps that must stay alive; if one closes, it is relaunched automatically (the interval is configurable).
- **Automatic arrangement**: every matching window is moved to the monitor and cell you assigned.
- **Tiling**: set rows × columns per screen yourself (up to 3×3) or leave it automatic.
- **Pin**: lock an app to a specific cell; the rest fill in order.
- **Borderless**: remove the title bar so windows sit edge-to-edge.
- **Argument-aware**: the same app with different arguments counts as a separate window.
- **Largest window**: when one app has several windows, pick the largest one.
- **Per-app Enable**: the checkbox on each list row can be turned off temporarily without removing the entry. On **Keep Apps Running** it stops the keep-alive relaunch; on **Arrange Windows** it stops window positioning. The two effects are independent.
- **Update check**: on **Display & Settings**, TileKeeper can check GitHub for the latest release and open its download page. The app never replaces its own files automatically.
- **Process protection**: by default Task Manager cannot end TileKeeper from a standard user account. Turn it off with **Block Task Manager End Task for standard users** on **Display & Settings**, then restart. Exit still works from the **Exit** tray menu.

Good for SCADA and VNC/RDP monitoring, but it works for anything whose windows need to stay put — including Andon screens: performance boards, production counters, dashboards, and similar apps side by side on one screen, always returning to place even when the display is turned off and on again. To start automatically with Windows, put a TileKeeper shortcut in the Startup folder (Win+R → `shell:startup` → paste the shortcut).

## How to use

1. Download `TileKeeper-win.zip` from the [releases page](https://github.com/ASQAL90/TileKeeper/releases/latest) (requires .NET Framework 4.8). TileKeeper has no installer; extract the ZIP to its own folder.
2. Run `TileKeeper.exe`; the icon appears in the tray.
3. Right-click the icon → **Show**, open the **Keep Apps Running** tab, click **Add...**, and pick a `.lnk`, `.appref-ms`, `.rdp`, `.vnc`, or `.exe`.
4. Turn on **Keep Running** and set the interval (15–30 seconds is enough).
5. Open the **Arrange Windows** tab, check the apps on the screens you want, and set **Rows**/**Cols**.
6. Click a cell in the preview to pin an app to that cell.
7. Click **Save & Close**. Done.

Two VNC sessions to the same server? Create two shortcuts with different arguments, add both, check both on screen 2, set **Cols = 2**, and turn on **AutoFit**. After every reconnect, both return to their places automatically.

## Screenshots

|  |  |
|---|---|
| ![Keep Apps Running tab](https://asqal90.github.io/TileKeeper/screenshot-programs.png) | ![Arrange Windows tab](https://asqal90.github.io/TileKeeper/screenshot-position.png) |
| Keep Apps Running — app list, **Enabled** checkbox, Program and Path columns | Arrange Windows — screens 1–4, 3×3 cells, AutoFit, Borderless |
| ![Display & Settings tab](https://asqal90.github.io/TileKeeper/screenshot-system.png) | ![Tray menu](https://asqal90.github.io/TileKeeper/screenshot-tray-menu.png) |
| Display & Settings — display resolution hold and update check | Tray menu — Show, About, Exit |

## Adding programs

There are two ways: drag a file from Explorer straight onto either list (**Keep Apps Running** or **Arrange Windows**), or click **Add…** and pick the files — several at once is fine. **Remove** deletes the row and also clears that program from every screen list. To change the file on a row, remove it and add the new one. Adding an entry in **Keep Apps Running** also adds the same row to **Arrange Windows**; after that, Enable and Remove work independently in each list.

![Add button and drop area](https://asqal90.github.io/TileKeeper/screenshot-programs-annotated.png)

| File | Description |
|---|---|
| `.lnk` | Any shortcut: desktop, Start menu, or a ClickOnce shortcut |
| `.exe` | The program itself |
| `.rdp` | Saved Remote Desktop connection, the file you normally double-click |
| `.vnc` | Saved VNC connection; opened with the installed viewer (TightVNC, UltraVNC, RealVNC, and similar) |
| `.appref-ms` | ClickOnce application from the Start menu |

The same file is not added twice. Two shortcuts to the same program with different arguments stay as two rows, so two VNC hosts or two SCADA views keep their own positions. TileKeeper cannot add itself.

Text files, documents, images, or videos cannot be relaunched yet — even though they can be picked through **All Files**. The support plan and limits are in [`docs/SUPPORTED-FILES.md`](docs/SUPPORTED-FILES.md).

## Example layouts

How TileKeeper behaves across several monitors for industrial use: SCADA Line 1, PIB Monitoring, Production Performance, Quality Tracking, Production Lot Tracking, Alarm Management, Utility & Energy, CCTV, and Server & Network. With **Borderless** unchecked, typical WinForms/WPF windows keep their title bar and thin border; with Borderless on, the title bar and border are removed so windows sit edge-to-edge. With **AutoFit** on, each window fills its tile; with AutoFit off, every program fills the monitor working area.

Every image in this section is a **design mock-up, not a real screenshot and not real production output**. Numbers, line names, alarms, monitors, apps, and layouts are invented for illustration. Any resemblance to an actual plant, line, or system is coincidental. Screenshots from real use cannot be published because they contain sensitive and confidential company data.

|  |  |
|---|---|
| ![SCADA borderless and PIB Monitoring with a title bar and border](https://asqal90.github.io/TileKeeper/mock-2-apps.png) | ![Mixed Borderless on/off and AutoFit on/off across four monitors](https://asqal90.github.io/TileKeeper/mock-4-apps.png) |
| AutoFit on: SCADA borderless, PIB border mode (title bar + thin border) | Four monitors: SCADA borderless, PIB border mode, Performance + Quality with title bars, Lot Tracking full-area with AutoFit off |
| ![Three monitors showing borderless, border mode, and AutoFit off](https://asqal90.github.io/TileKeeper/mock-6-apps.png) | ![Four monitors alternating borderless and border mode](https://asqal90.github.io/TileKeeper/mock-9-apps.png) |
| Three monitors: control borderless, production border mode, traceability full-area without a title bar (AutoFit off) | Four monitors, nine apps: borderless and border mode alternate, AutoFit on |

## Download

### v1.2.5 (latest)

Cleanup in this release:

- **Cleaner repository and source archives**: internal presentation material and a duplicate HTML guide were removed; release source zips no longer carry internal documents.
- **Trimmed About credits**: the author identity, contact details, and license remain.
- Window arrangement behavior and config format remain the same as v1.2.4.

### v1.2.3

Fixes in this release:

- **Screen 1–4 checklist** is rebuilt from the checks visible in the UI. Unsaved unchecks no longer reappear when an app is added, and the same app cannot stay checked on two screens. Grayed rows can still be unchecked.
- **Disconnected screens stay cleanable**: their checklist and grid map remain active for unchecking, Clear cell, and Auto-fill, but new programs cannot be assigned to that screen. Moving a program to a connected screen automatically clears the old check on the disconnected screen.
- **Config is more resilient**: invalid XML, empty files, duplicate keys, missing config, or a config with missing keys are recovered automatically from a healthy backup or merged with defaults. The repaired result is written to the config file the app actually reads; damaged files are archived under `%AppData%\TileKeeper\broken\`. `user.config` is no longer used to store the version, so the `userSettings` section error does not return.
- **Timers are validated to 1–3600 seconds and written back immediately**. Empty/non-numeric values use defaults, extreme values are clamped; there are no more crashes or negative/zero timers.
- **CSV lists, slots, pins, and reserved cells** are safer with misaligned configs or values outside the 3×3 grid.
- **Backups are not overwritten by damaged config**, and a failed Save shows an error without closing the window (including a specific message for a read-only config).

Release `v1.2.2` remains available as history.

### v1.2.2

Fixes and adjustments in this release:

- **The X in the title bar** hides the window to the systray again (without changing `ShowInTaskbar` when the window opens).
- The form is now **fixed size** — it cannot be resized or maximized.
- The **Screen 1–4** lists are extended so their bottoms line up with the **grid map**; the grid map no longer overlaps the **Borderless** checkbox.
- On the **Display & Settings** tab, the **About** button moved to the bottom right and **Process Protection** took its old spot.
- The **Reset Programs & Layout** button now shows a confirmation warning (default **No**), then permanently deletes and resets all `app.config` values — including the backup in `%AppData%\TileKeeper\`.
- **Enable** checkboxes on Arrange rows and **ScreenN** checkboxes take effect on the next cycle without Save.
- **Row identity is now stable**: every program gets a persistent ID in `app.config`, and `Screen1`–`Screen4` plus grid pins store that ID instead of names/arguments that change when duplicates exist. Remove deletes exactly one ID; sibling entries with the same name/arguments are not removed or shown as duplicates. Old config is migrated once automatically when the app opens, with a backup made first.
- Less flicker when opening the window from the tray: `Screen.AllScreens` is cached, config is saved in one pass, and list rebuilds are wrapped in repaint suppression.

Release `v1.2.1` remains available as history.

### v1.2.1

Fixes in this release:

- Fixed `NullReferenceException` when the **Enable** checkbox in **Arrange Windows** was checked/unchecked. Rows being added/removed are no longer read while the live snapshot is refreshed.
- Removed the path that could make the app open replacement processes repeatedly; only one instance is allowed now and `app.config` repair runs in that same process.

Releases `v1.2.0` and `v1.2.1` remain available as history, but the `v1.2.5` package is the recommended one.

### v1.2.0

| File | Description |
|---|---|
| [TileKeeper-win.zip](https://github.com/ASQAL90/TileKeeper/releases/latest/download/TileKeeper-win.zip) | `TileKeeper.exe` + `TileKeeper.exe.config`, no installer |
| [SHA256SUMS.txt](https://github.com/ASQAL90/TileKeeper/releases/latest/download/SHA256SUMS.txt) | SHA-256 checksum |

Main changes in v1.2.0:

- **Enable** checkboxes take effect on the next cycle without Save. Running apps are not closed.
- Adding a program in **Keep Apps Running** automatically adds the same row in **Arrange Windows**. After that, Enable/Remove in the two lists are independent.
- **Remove** also removes the program from all four screen lists, so no orphaned entries are left behind.
- The **Edit** button was removed; replace a target with Remove then Add.
- The **Arrange Windows** list shows about six rows without enlarging the window.
- Double-clicking the tray icon opens the window, with no reload or redraw.

### v1.1.0

- Separate **Enable** checkboxes for **Keep Apps Running** and **Arrange Windows**.
- **Check for updates** and **Open release page** buttons on the **Display & Settings** tab.
- English UI: **Keep Apps Running**, **Arrange Windows**, **Display & Settings**, **Save & Close**, **Reset Programs & Layout**.
- **Process Protection** option (`EnableTerminateProtection`, on by default) that can be turned off and applied after a restart.

### v1.0.0

Previous release: [v1.0.0](https://github.com/ASQAL90/TileKeeper/releases/tag/v1.0.0).

Requires .NET Framework 4.8. Builds are unsigned, so SmartScreen may warn on first run: choose **More info**, then **Run anyway** (on Indonesian Windows: **Info selengkapnya**, then **Jalankan saja**). There is no installer; extract the ZIP to its own folder and run `TileKeeper.exe`. Full steps are in the [install section of the site](https://asqal90.github.io/TileKeeper/en/#pasang). If something goes wrong, see the [TileKeeper troubleshooting guide](https://asqal90.github.io/TileKeeper/en/guide.html).

## License

MIT, see [LICENSE](LICENSE). `nunit.framework.dll` in the test project carries its own license.
