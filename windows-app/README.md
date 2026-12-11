# NEON-WALLPAPER — Windows desktop edition

Native Windows desktop application built with C# / WPF, WPF UI Fluent controls and Windows DWM materials.

## What is implemented

- Media library: import photos and videos from files or folders.
- Supported image extensions: PNG, JPG/JPEG, BMP, WEBP, GIF.
- Video playback through LibVLC (MP4, MKV, MOV, WEBM, AVI, WMV, M4V and other formats/codecs supported by VLC).
- Mixed playlists, photo-only playlists and video-only playlists.
- Photo slideshow interval (5–3600 seconds).
- Shuffle mode.
- Video advances to the next playlist item when playback ends.
- Pause / continue / stop controls.
- Live video mute and volume controls (0–100%).
- Media library and preferences saved in `%APPDATA%\NEON-WALLPAPER\settings.json`.
- Live wallpaper host window is attached to the Windows desktop layer behind desktop icons.

## Windows 11 visual materials

The app requests its backdrop from the Windows Desktop Window Manager (DWM). The main FluentWindow explicitly enables `ExtendsContentIntoTitleBar`, which WPF UI requires before it will apply a system backdrop. The app checks whether the selected backdrop is supported and checks the result of the DWM call instead of silently reporting success.

- **Acrylic** is selected by default through WPF UI's FluentWindow backdrop manager. It is the translucent, frosted-glass material.
- The window uses Fluent-styled WPF controls, rounded Windows-style window chrome and the system light/dark theme.
- **Mica** is an opaque material that samples the desktop wallpaper and applies the Windows theme tint.
- **No system material** disables the DWM backdrop.

The distinction matters: Mica is not transparent glass. Microsoft documents Mica as opaque and Acrylic as semi-transparent. The app's semi-transparent panels allow the window backdrop to show through. In this WPF edition, Acrylic is applied at the window level; individual cards reveal that material through translucent fills rather than each card owning a separate independent blur surface.

The whole-window opacity slider is separate from the DWM material. Keep it at 100% for crisp text and controls while Acrylic provides the glass effect. DWM system backdrops require Windows 11 build 22621 or later. Also enable Windows Settings → Personalization → Colors → Transparency effects. Windows may disable materials in Remote Desktop sessions or when the compositor/GPU cannot provide them.

## Live wallpaper implementation notes

The wallpaper window uses the Explorer desktop shell's WorkerW/Progman hosting technique to sit behind desktop icons. The WorkerW creation message is undocumented Windows shell behavior. A Progman fallback is included for newer Windows 11 desktop compositions, but shell updates can change this behavior.

The wallpaper surface spans the Windows virtual desktop as one canvas. On a multi-monitor setup, the same video/image canvas spans the combined monitor area; per-monitor playlists and independent playback are not implemented yet.

## Requirements

- Windows 11 recommended.
- .NET 8 SDK (x64 build).
- Internet access for the first NuGet restore.

## Build and run

Open this folder and run `build.bat`.

Or use PowerShell:

```powershell
dotnet restore .\NEON-WALLPAPER.csproj
dotnet build .\NEON-WALLPAPER.csproj -c Release
dotnet run --project .\NEON-WALLPAPER.csproj
```

Publish a self-contained Windows x64 folder:

```powershell
dotnet publish .\NEON-WALLPAPER.csproj -c Release -r win-x64 --self-contained true
```

Output folder:

`bin\Release\net8.0-windows\win-x64\publish\`

LibVLCSharp.WPF and the Windows LibVLC native runtime are restored from NuGet and copied into the build/publish output.

## Verification

A Windows GitHub Actions build is configured in `.github/workflows/windows-build.yml`. It restores packages, builds Release, publishes the self-contained x64 folder and uploads it as an artifact.

A successful CI build verifies compilation and packaging. Actual playback, DWM materials and desktop-shell placement must still be smoke-tested on the target Windows 11 PC because they depend on the local Windows build, graphics driver, codecs and Explorer desktop composition.
