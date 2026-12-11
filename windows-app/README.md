# NEON-WALLPAPER — Windows native edition

This is the native C# / WPF edition alongside the Python prototype in the repository root.

## Visual features

- Windows 11 system backdrop integration through DWM: Mica and Acrylic.
- Rounded native window corners and dark title-bar preference.
- Adjustable whole-window opacity (35–100%).
- Settings persist in `%APPDATA%\NEON-WALLPAPER\settings.json`.
- Neon-accented library and personalization pages.
- Media import from files or folders.

## Requirements

- Windows 11 recommended (Mica/Acrylic system backdrop attributes require supported Windows 11 builds).
- .NET 8 SDK.

## Build and run

Open PowerShell in the `windows-app` folder:

```powershell
dotnet restore
dotnet run
```

Or publish a self-contained Windows x64 build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

## Transparency settings

- **Mica** uses the Windows 11 desktop-aware matte material.
- **Acrylic** requests the more glass-like transient system backdrop.
- **Transparent background** disables the DWM system backdrop.
- The opacity slider changes the opacity of the entire application window from 0% (fully invisible) to 100%. At 0%, the window cannot be seen until you switch back to it through the taskbar or Alt+Tab.

Windows controls the actual appearance of system materials. Acrylic/Mica may fall back on unsupported Windows versions, power-saving modes, or remote desktop sessions.

## Current development status

This is a native Windows UI and media-library foundation. The Apply/Pause/Stop buttons are not yet connected to a live wallpaper renderer. Actual video playback behind desktop icons, playlist scheduling, and media audio control remain future implementation work.
