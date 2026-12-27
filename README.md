# Auto Presets for Dolby Access

[Українською](README.uk.md) · [Download the latest Windows release](../../releases/latest)

Switch **Dolby Access** profiles automatically when you move between a movie, a game and a music player. The utility runs in the Windows notification area. It opens Dolby Access when needed, checks the selected profile and closes the window it opened. A window you opened yourself stays open.

**This independent utility works exclusively with Dolby Access.** It does not install Dolby Atmos, provide a license or change the Windows spatial sound provider. It is not affiliated with Dolby Laboratories.

## Before you start

- Windows 11 x64 with .NET Framework 4.8 and **two active displays**. This release keeps automation on a secondary display.
- [Dolby Access](https://apps.microsoft.com/detail/9n0866fs04w8) with working headphone profiles. Tested with Dolby Access 3.27.14810.0. The utility's interface is in Ukrainian.
- Set up your headphones in Dolby Access first. Move its window to the secondary display and open Settings once. You can then close it.

## Quick start

1. Download `AutoPresetsForDolbyAccess.exe` from [Releases](../../releases/latest) and keep it in a permanent folder. The executable is unsigned. A build script is included if you prefer compiling locally.
2. Run the executable. Choose a profile beside each application. Use **Додати .exe…** to add an app and **Зберегти** to save.
3. Leave the utility running in the tray. Double-click its icon to edit rules. Right-click for a manual profile, **Автоматично** to resume automation, or **Вийти** to quit.

| Example application | Default profile |
| --- | --- |
| mpv, VLC, MPC-HC, PotPlayer | Movie |
| Spotify, AIMP, foobar2000 | Music |
| Recognized Steam games | Game |

You can also choose Voice or Custom 1–3. Rules use the executable name. The focused matching app wins. When focus moves to an unrelated window, the previous match remains active while its window exists. Otherwise the first matching rule wins. When no rule matches, the previous profile can be restored. The default delay is two seconds. Pausing playback does not close an application's window.

## Limits and troubleshooting

- Windows may briefly show Dolby Access or move focus. If the window is on the primary display, move it to the secondary display. Check Dolby Access for onboarding or sign-in prompts if switching fails.
- The utility uses Windows UI Automation. A Dolby Access update that changes control IDs can interrupt switching. Steam detection uses the installation path, so add an explicit rule for any missed game.
- Exit the old Preset Pilot before launching this version. They share a single-instance lock and settings.
- Settings, backups and a local status log with app names are stored in `%LOCALAPPDATA%\PresetPilot`. The utility sends no telemetry. Optional login startup uses the current user's Run entry named `PresetPilot`. Disable startup before moving or removing the executable.

## Build

Run `build.cmd` from the checked-out repository on 64-bit Windows. It uses the system .NET Framework compiler and creates `dist\AutoPresetsForDolbyAccess.exe`. No NuGet packages are required.
