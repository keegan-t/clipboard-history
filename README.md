# Clipboard History

A lightweight Windows clipboard manager built with C# WPF. Keeps a searchable history of all text and image copies, and runs silently in the system tray.

![Main Window](Screenshots/main-window.png)

---

## Features

### Clipboard History
Automatically captures any text or images you copy. Entries are stored locally in a SQLite database and persist across reboots.

- Track which app each item was copied from
- Pin important entries to their own section
- Configure history limits for text and images

### Quick Pick - `Ctrl+Alt+V`
A fast popup that appears near your cursor for instant access to recent clipboard entries.

![Quick Pick](Screenshots/quick-pick.png)

- **Enter** - paste directly into your active application
- **Shift+Enter** - copy to clipboard only
- Type to filter entries by content

### Quick Calculator - `Ctrl+Alt+C`
A minimal expression calculator that pops up near your cursor.

![Quick Calc](Screenshots/quick-calc.png)

- Standard math: `(100 - 32) * 5 / 9`
- Powers: `2^10`
- Trig and math functions: `sin(pi/2)`, `sqrt(144)`, `abs(-5)`
- Constants: `pi`, `e`
- Auto-completes missing brackets: `1 + 2) * 3)` → `((1 + 2) * 3)`
- Time arithmetic: `1:30:00 - 45:00` → `45:00`
- **Enter** - paste result · **Shift+Enter** - copy only

---

## Installation

Download the latest `ClipboardHistory.exe` from the [Releases](../../releases) page and run it - no installer required. The app will appear in your system tray.

To have it start automatically with Windows, open Settings from the tray icon and enable **Launch on startup**.

---

## Hotkeys

| Shortcut     | Action                |
|--------------|-----------------------|
| `Ctrl+Alt+V` | Open Quick Pick       |
| `Ctrl+Alt+C` | Open Quick Calculator |

Both popups close when you click away or press `Escape`.

---

## Settings

Right-click the tray icon → **Settings** to configure:

- **Max text entries** - how many text items to keep (default 1,000)
- **Max image entries** - how many images to keep (default 200)
- **Quick pick count** - number of entries shown in the Ctrl+Alt+V popup
- **Launch on startup** - run automatically when you log into Windows
- **Clear all history** - permanently wipe all stored entries

---

## Building from Source

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
git clone https://github.com/keegan-t/clipboard-history.git
cd clipboard-history
dotnet build
```

To publish a self-contained executable:

```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish
```

---

## Data Storage

All data is stored locally under `%APPDATA%\ClipboardHistory\`:

| Path            | Contents                                 |
|-----------------|------------------------------------------|
| `history.db`    | SQLite database (text entries, metadata) |
| `Images\`       | Image files (PNG)                        |
| `settings.json` | App settings                             |
