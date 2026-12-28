# MouseGuard

**English** · [Русский](README.ru.md) · [Español](README.es.md)

If your pointer hits an invisible wall after you leave an app or a game, MouseGuard checks whether Windows still limits the cursor to a rectangle. It can release that restriction automatically or on demand.

**[Download MouseGuard.exe](https://github.com/ksandorx/MouseGuard/releases/latest/download/MouseGuard.exe)** · [All releases](https://github.com/ksandorx/MouseGuard/releases)

Windows 10 and 11 · .NET Framework 4.8 · No installer or administrator privileges needed

![MouseGuard status panel showing the three counters](docs/status-en.png)

## Start here

1. Save `MouseGuard.exe` in a folder you want to keep and run it. The download is unsigned. You can compare its SHA-256 hash with the one in the release notes or build from source.
2. Find the green check mark near the clock. If Windows hides it, open the tray overflow. Left-click to see the status, right-click for settings, pause and exit.
3. If the icon is out of reach, press **Ctrl+Alt+F9** to release a restriction. When that shortcut is taken, MouseGuard tries **Ctrl+Alt+Shift+F9**. The window shows the available shortcut.
4. MouseGuard follows your Windows display language and falls back to English. Choose **Language** in the window or tray menu to switch immediately. Starting at sign-in is optional and off by default.

## [101 languages](docs/LANGUAGES.md) and two bonus modes

Open **Language** from the tray or status window. Search by native name, English name, Russian name or code. Try `sah` for Sakha or `eo` for Esperanto. Preview a translation, then press **Enter** to apply or **Esc** to cancel. **Windows** restores automatic selection.

Try **Pirate** to drop anchor instead of pausing, or **Emoji** for a mostly pictorial interface. Both are opt-in. The tray menu always includes the word **Language** so you can switch back.

<details>
<summary>See the language picker and Pirate mode</summary>

![Search, preview, Windows, Pirate and Emoji controls](docs/picker.png)

![MouseGuard on watch in Pirate English](docs/status-pirate.png)

</details>

The translations are built in and work offline. Native speakers have not reviewed every language. [Corrections are welcome](docs/LANGUAGES.md#contributing).

## What it does

- A persistent restriction is checked again right before release. Automatic intervention is suspended while dragging, using menus, when an app captures the mouse, in detected full-screen windows and when the pointer is hidden. Manual release remains available.
- Optional pointer assistance compares relative mouse input with cursor movement. If movement continues in one direction while the pointer stalls inside the screen, MouseGuard can nudge it by up to 12 pixels per axis. This option is on by default. Turn it off to keep only boundary checks.
- Screen edges stay in place. MouseGuard does not wrap the pointer, change sensitivity or repair a lost wireless connection. If an app intentionally confines your pointer, pause protection from the tray.

## Check the signal

Move the mouse with the status window open. If the movement indicator stays idle, check your mouse sensor, battery and USB connection. The disconnect counter counts mouse removal events reported by Windows. Short wireless dropouts may not register. An amber icon indicates limited monitoring or an active capture, and gray means paused.

## Privacy and removal

MouseGuard processes relative motion in memory and keeps session counters. It does not record your pointer path, install a keyboard hook or use the network. The global shortcut is registered with Windows.

Exit from the tray before replacing the executable. To uninstall, disable startup, exit and delete the EXE. The language and assistance preferences are stored under `HKCU\Software\MouseGuard`. Optional startup uses the `MouseGuard` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Build and test

On Windows with .NET Framework 4.8, open PowerShell in the repository folder.

```powershell
.\build.ps1
```

The script uses the built-in .NET Framework C# compiler, embeds the compressed translations, icon and license, builds `MouseGuard.exe` and runs `Tests.exe`. No package downloads are needed. The tests simulate restrictions without moving your cursor. For an optional off-screen dashboard check, run `.\Tests.exe --preview es` with any [language code](docs/LANGUAGES.md).

To report an issue, include your Windows version, monitor layout, the active app and which counter changed. Please omit personal data. UI translations live in [Languages](Languages).

[MIT license](LICENSE) · Copyright 2026 ksandorx
