# NEON-WALLPAPER — Windows desktop edition

Native Windows desktop application built with C# / WPF for Windows 11.

## What is implemented

- Media library: import photos and videos from files or folders.
- Supported image extensions: PNG, JPG/JPEG, BMP, WEBP, GIF.
- Video playback through LibVLC (MP4, MKV, MOV, WEBM, AVI, WMV, M4V and other formats/codecs supported by VLC).
- Mixed playlists, photo-only playlists and video-only playlists.
- Photo slideshow interval (5–3600 seconds).
- Shuffle mode.
- Video advances to the next playlist item when playback ends.
- Pause / continue / stop controls.
- Video mute setting.
- Media library and preferences saved in `%APPDATA%\NEON-WALLPAPER\settings.json`.
- Live wallpaper host window is attached to the Windows desktop layer behind desktop icons.

## Windows 11 visual materials

The app requests its backdrop from the Windows Desktop Window Manager (DWM):

- **Acrylic** is selected by default. It is the translucent, frosted-glass material.
- **Mica** is an opaque material that samples the desktop wallpaper and applies the Windows theme tint.
- **No system material** disables the DWM backdrop.

The distinction matters: Mica is not transparent glass. Microsoft documents Mica as opaque and Acrylic as semi-transparent. The app's semi-transparent panels allow the window backdrop to show through.

The whole-window opacity slider is separate from the DWM material. Keep it at 100% for crisp text and controls while Acrylic provides the glass effect. DWM system backdrops require supported Windows 11 builds (22621 or later); Windows may disable materials in some power-saving or remote-session conditions.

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
