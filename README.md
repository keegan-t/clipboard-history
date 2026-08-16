# <img src="Resources/Icons/app.ico" height="40" align="top" alt=""> Clipboard History

A lightweight Windows clipboard manager built with C# WPF. Keeps a searchable history of all text and image copies, and runs silently in the system tray.

<img src="Screenshots/main-window.png" width="400" alt="Main Window">

---

## Features

### Clipboard History
Automatically captures any text or images you copy. Entries are stored locally in a SQLite database and persist across reboots.

- Displays the source application and timestamp for each entry
- Automatically detects and previews CSS/hex colors
- Shows dimensions for copied images
- Search history by keyword
- Pin important entries to their own section
- Configure history limits for text and images
- Delete individual entries

### Quick Pick - `Ctrl+Alt+V`
A fast popup that appears near your cursor for instant access to recent clipboard entries.

<img src="Screenshots/quick-pick.png" width="333" alt="Quick Pick">

- Use arrow keys or mouse to navigate entries
- Type to filter entries by content
- **Enter** - paste directly into your active application
- **Shift+Enter** - copy to clipboard only

### Quick Calculator - `Ctrl+Alt+C`
A minimal expression calculator that pops up near your cursor.

<img src="Screenshots/quick-calc.png" width="320" alt="Quick Calc">

- Standard math: `(100 - 32) * 5 / 9`
- Trig and math functions: `sin(pi/2)`, `sqrt(144)`, `abs(-5)`
- Constants: `pi`, `e`
- Auto-completes missing brackets: `1 + 2) * 3)` → `((1 + 2) * 3)`
- Time arithmetic: `1:30:00 - 45:00` → `45:00`
- **Enter** - paste result
- **Shift+Enter** - copy only
- **Down Arrow** - use result as next input

---

## Installation

Download the latest `ClipboardHistory.exe` from the [Releases](../../releases) page.

Before running it, move the exe to a permanent location - for example:

```
%LOCALAPPDATA%\Programs\ClipboardHistory\ClipboardHistory.exe
```

This matters if you plan to enable **Launch on startup**: the app registers its current path in the Windows registry, so moving the exe afterwards will break auto-start.

Once it's in place, run it - no installer required. The app will appear in your system tray.

> **Note:** Windows may show a SmartScreen warning since the app isn't code-signed. Click "More info" → "Run anyway" to proceed.

---

## Hotkeys

| Shortcut     | Action                |
|--------------|-----------------------|
| `Ctrl+Alt+V` | Open Quick Pick       |
| `Ctrl+Alt+C` | Open Quick Calculator |

Both are defaults and can be changed under **Settings → Shortcuts**. Click a box and press
the combination you want. Windows reserves some combinations for itself, `Win+V` among them,
and those are rejected with a message rather than silently failing.

Both popups close when you click away or press `Escape`.

---

## Settings

Right-click the tray icon → **Settings** to configure:

- **Max text entries** - how many text items to keep (default 1,000)
- **Max image entries** - how many images to keep (default 200)
- **Shortcuts** - the key combination that opens each popup
- **Quick pick count** - number of entries shown in the quick pick popup
- **Launch on startup** - run automatically when you log into Windows
- **Clear all history** - permanently wipe all stored entries

## Other

- Copy toast - a brief notification appears in the bottom-right corner whenever something is copied
- System tray icon - the app minimizes to tray instead of closing. Right click > Quit to full exit the app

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
dotnet publish ClipboardHistory.csproj -c Release -r win-x64 --self-contained true \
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
