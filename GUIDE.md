# Atmos AutoSwitch · User guide

[Download the latest Windows release](../../releases/latest) · [Ukrainian guide](README.uk.md)

Automatically switch **Dolby Atmos for Headphones** and **Dolby Access presets** for each game or app. The Dolby Atmos indicator shows the current headphone mode on the default Windows output. The utility runs in the Windows notification area.

**This independent utility works exclusively with Dolby Access.** It does not install Dolby Atmos or provide a license. It is not affiliated with Dolby Laboratories.

> [!IMPORTANT]
> **Why does Dolby Access open by itself?** Atmos AutoSwitch may open Dolby Access for a few seconds to switch profiles. The window closes automatically after a successful switch. If Dolby Access is already open, it stays open. If switching fails, check the status message in Atmos AutoSwitch.

Preset buttons in the main window mirror the tray menu. Choose **Auto** to resume rule matching.

## Background switching (beta)

Standard mode is the default. To use the beta, close games and players, enable Dolby Atmos for Headphones on the desired output and close Dolby Access. Select **Background switching (beta)** and confirm calibration. Dolby Access opens once and cycles through seven presets. Audio changes briefly. Keep the device connected until the original profile returns. Select **Save**.

Keep Dolby Access closed during automatic switching. Atmos AutoSwitch reads the Windows audio effect settings directly. Dolby Access can show an older selection. Calibration files stay in `%LOCALAPPDATA%\PresetPilot\profiles-v1` and are specific to one output. Select **Calibrate device** after editing presets or changing outputs. An unknown configuration blocks background switching. Turn off the beta and save to use standard mode again.

Tested with Dolby Access 3.27.14810.0 on a single Windows 11 output. Dolby updates and other devices may use different settings.

## Game audio guides

Click the Atmos support badge or select a row and press F1. Green means official PC Atmos support, blue indicates a community spatial audio test, amber indicates in-game HRTF, and gray means no verified guidance. The suggested headphone settings are our recommendations. Apply recommendations edits the row. Review it and click Save. The utility leaves in-game settings alone.

Guides work offline. Update checks also look for a newer [game catalog](src/games.json) on GitHub. The utility downloads a single catalog and matches Steam IDs locally without sharing your game list.

## Steam games

Enable **Steam detection** and save to scan local libraries at startup. **Scan Steam** repeats the scan manually. The scanner checks the manifest, installation folder and executable. If a game has multiple launchers, hover over the row to check the executable or add a manual rule.

## Per-game Dolby Atmos

Choose **Dolby Atmos** for each app and save. **Unchanged** keeps the existing preset behavior. **On** selects Dolby Atmos for Headphones. **Off** disables spatial sound and skips profile selection. Add an explicit game rule to override Steam detection.

Windows applies this to the default output, including other apps playing on it. When the rule ends, the utility restores the original format independently of profile restoration. Exit through the tray to restore it before closing. A forced shutdown can leave the last mode active.

The Windows ZIP includes all files from NirSoft SVCL 1.28. If building from source, extract [NirSoft SVCL x64](https://www.nirsoft.net/utils/sound_volume_command_line.html) 1.28 into `spatial` beside the app. The utility checks `spatial\svcl.exe` against SHA-256 `0C4738296D253495BC995DA7B5938E27B306C8F204DC9F7D4D5D455F1D8D3E38` before running it. Other builds are rejected. Unrecognized Windows endpoint properties stop switching.

## Tray, pause and updates

Hover over the tray icon for Atmos status, the last confirmed preset, the triggering app and the output device. A dash means no preset has been read yet. Windows limits the tooltip length, so long names are shortened.

Click **Pause** next to Dolby Atmos or use the tray menu. Pause for 15 minutes, one hour, until the matched app exits or until the utility restarts. **Resume** rechecks your rules. Pausing leaves sound as it is and defers automatic changes, including restoration.

Atmos rules stay tied to the original output for that game session. Switching outputs does not transfer the game's Atmos setting to another device. After the game exits or crashes, restoration targets the original device. Keep the utility running if that device is disconnected so it can retry when it returns.

Use **Check for updates** in settings or the tray menu. You can disable daily checks in the tray. Checks request the latest stable release via the GitHub API. GitHub receives normal request data including your IP address. Rules and app names stay local. After confirmation, the utility downloads the ZIP, checks its SHA-256 against GitHub metadata and restarts. Save edits first. The app folder must be writable. The previous EXE remains in a `.update-…/previous` subfolder.

## Screenshots

| Dark | Light |
| --- | --- |
| [![Application rules in dark mode](docs/screenshots/en-dark.png)](docs/screenshots/en-dark.png) | [![Application rules in light mode](docs/screenshots/en-light.png)](docs/screenshots/en-light.png) |

Use the moon, sun or computer icon to choose **Dark**, **Light** or **System**. Dark is the default. Select **Save** to keep the theme or **Cancel** to undo the preview.

The rules table shows app and game titles when available. The utility checks local Steam manifests, known app names and executable metadata. Hover over a name to see the executable or double-click to edit it. Matching still uses the executable name.

## Before you start

- Windows 11 x64 with .NET Framework 4.8. **One monitor is enough.** With multiple displays, the utility prefers a secondary screen for new windows.
- [Dolby Access](https://apps.microsoft.com/detail/9n0866fs04w8) with working headphone profiles. Tested with Dolby Access 3.27.14810.0.
- Set up your headphones in Dolby Access first. Open its Settings tab once. You can then close it.

## Interface language

Choose **Language** in the upper right to preview English, Ukrainian, German, Polish, French or Spanish. The settings window and tray menu update immediately. **Save** keeps your choice and **Cancel** restores the previous language. The selection only affects this utility.

**English is the default**, including when upgrading from 1.0. Select **Use Windows language** to follow your Windows display language. Unsupported languages fall back to English. To switch from Ukrainian, look for **Мова**, select **English**, then click **Save**.

## Quick start

1. Download ZIP from [Releases](../../releases/latest). Extract the entire archive and run `AtmosAutoSwitch.exe` alongside the `spatial` folder. Both executables are unsigned. If upgrading with Windows startup enabled, save settings again to update the startup path.
2. Run the executable. Choose a profile beside each application. Use **Add .exe…** to add an app and **Save** to save. Use **Add manually** to type the process name. **Remove** deletes only the selected rule.
3. Leave the utility running in the tray. Double-click its icon to edit rules. Right-click for a manual profile, **Automatic** to resume automation, or **Exit** to quit.

| Example application | Default profile |
| --- | --- |
| mpv, VLC, MPC-HC, PotPlayer | Movie |
| Spotify, AIMP, foobar2000 | Music |
| Recognized Steam games | Game |

You can also choose Voice or Custom 1–3. Rules use the executable name. The focused matching app wins. When focus moves to an unrelated window, the previous match remains active while its window exists. Otherwise the first matching rule wins. When no rule matches, the previous profile can be restored. The default delay is two seconds. Pausing playback does not close an application's window.

## Limits and troubleshooting

- Windows may briefly show Dolby Access or move focus. Check Dolby Access for onboarding or sign-in prompts if switching fails.
- The utility uses Windows UI Automation. A Dolby Access update that changes control IDs can interrupt switching. Steam detection uses the installation path, so add an explicit rule for any missed game.
- Exit any running version of Auto Presets or the old Preset Pilot before launching this version. They share a single-instance lock and settings.
- Settings, backups and a local status log with app names are stored in `%LOCALAPPDATA%\PresetPilot`. The utility sends no telemetry. Optional login startup uses the current user's Run entry named `PresetPilot`. Disable startup before moving or removing the executable.
- When idle, the header shows the selected preset or the last known preset from the local Dolby Access log or cache (`last-profile`). With restoration enabled, `pending-profile.txt` saves the output device and preset names before switching so that a restart during playback preserves the original preset.

## Build

Run `build.cmd` from the checked-out repository on 64-bit Windows. It uses the system .NET Framework compiler and creates `dist\AtmosAutoSwitch.exe`. No NuGet packages are required.

## License

Copyright © 2026 Volodymyr Kikena

Atmos AutoSwitch is licensed under the [GNU General Public License version 3](LICENSE) (`GPL-3.0-only`). Keep copyright and license notices when redistributing it. Provide corresponding source for binaries as required by GPLv3. This software comes without warranty.

The optional [NirSoft SVCL](https://www.nirsoft.net/utils/sound_volume_command_line.html) utility in the `spatial` folder has separate terms. GPLv3 does not cover SVCL. Do not sell the archive containing SVCL or include SVCL in a commercial product. See [NOTICE.txt](NOTICE.txt) and the included `spatial/readme.txt`.
