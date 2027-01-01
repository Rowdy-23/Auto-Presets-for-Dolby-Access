<p align="center">
  <img src="docs/logo.png" alt="Atmos AutoSwitch" width="100" height="100">
</p>
<h1 align="center">Atmos AutoSwitch</h1>
<p align="center">Switch Dolby Atmos for Headphones and Dolby Access presets automatically for each game and app.</p>
<p align="center">
  <a href="https://github.com/Rowdy-23/Auto-Presets-for-Dolby-Access/releases/latest"><strong>Download for Windows</strong></a> &nbsp;·&nbsp;
  <a href="GUIDE.md">User guide</a> &nbsp;·&nbsp;
  <a href="README.uk.md">Українською</a> &nbsp;·&nbsp;
  <a href="LICENSE">GPL-3.0</a>
</p>

Turn Atmos off for a competitive game, switch to Movie when mpv opens, then restore your previous preset when the player closes.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/en-light.png">
    <img src="docs/screenshots/en-dark.png" alt="Preset shortcuts and per-app rules" width="760">
  </picture>
  <br>
  <sub>1.6.1 &nbsp;·&nbsp; <a href="docs/screenshots/en-dark.png">Dark</a> &nbsp;·&nbsp; <a href="docs/screenshots/en-light.png">Light</a></sub>
</p>

## Switch presets without opening Dolby Access

Enable **Background switching (beta)**, confirm calibration of all seven presets and click **Save**. Dolby Access opens for calibration. Leave it closed afterwards so preset changes happen in the background while you play or watch a movie.

Calibration is specific to each output. Repeat it after editing presets. Dolby Access itself may display an older selection. Standard mode remains the default.

## Does your PC game support Dolby Atmos?

Enable **Steam detection** to scan installed games at startup or click **Scan Steam**. Click a badge in the **Atmos support** column or select a row and press **F1** for sources and headphone tips.

| Badge | What it means |
| --- | --- |
| 🟢 Confirmed | Dolby or the developer confirms Atmos on PC. |
| 🔵 3D · Community | Players have tested spatial audio. |
| 🟠 In-game HRTF | The game has its own headphone processing. Atmos support is unconfirmed. |
| ⚪ No data | The catalog has no verified guidance yet. |

[See the Hogwarts Legacy guide](docs/screenshots/en-guide.png) · [Browse the game catalog](src/games.json)

**Background catalog updates.** The app includes 10 offline guides. Daily and manual update checks fetch newer guidance from GitHub independently of app releases. Your game list stays on your PC. Choose **Apply recommendations**, review the selected rule and click **Save**. Your in-game settings stay unchanged.

## Features

| | What you can do |
| --- | --- |
| **App rules** | Pick an executable or type its name. Steam game detection, friendly app names and an adjustable delay help manage your rules. |
| **Dolby Atmos** | Choose On, Off or Unchanged per app. Off disables spatial sound and skips the preset. |
| **Seven presets** | Choose Game, Movie, Music, Voice or Custom 1–3. Switch manually from the main window or tray or return to Auto. |
| **Restoration** | Restore the previous preset after an app closes or crashes. Atmos mode returns to its original output independently. |
| **Live status** | See Atmos status and the current or last known preset. Hover over the tray icon for the matching app and output. |
| **Pause** | Pause from the window or tray for 15 minutes, an hour, the current app session or until restart. |
| **Preferences** | Choose dark, light or system theme, six languages and optional Windows startup. Use one or more monitors. |
| **Updates** | Check manually or daily. Confirm before the utility downloads, verifies and installs an update. |

## Get started

1. Set up [Dolby Access](https://apps.microsoft.com/detail/9n0866fs04w8) and Dolby Atmos for Headphones on Windows 11 x64 with .NET Framework 4.8.
2. Extract the [release ZIP](../../releases/latest). Only the unsigned `AtmosAutoSwitch.exe` is required. To upgrade from 1.5.6, exit from the tray and replace `AtmosAutoSwitch.exe` manually. The old updater requires SVCL files. Starting with 1.6.0, use **Check for updates** in the app.
3. Launch the utility, set your rules and click **Save**. Double-click the tray icon to reopen settings.

> [!IMPORTANT]
> In standard mode, **Dolby Access may open briefly** to change a preset. AutoSwitch closes the window it opened after a successful switch. Audio changes affect every app using the same output.

[Setup, privacy, troubleshooting and build instructions](GUIDE.md) · [Third-party notices](NOTICE.txt)

© 2026 Volodymyr Kikena · [GPL-3.0-only](LICENSE). Independent utility for Dolby Access. Dolby licenses are sold separately.
