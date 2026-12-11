# NEON-WALLPAPER

A Windows desktop wallpaper manager prototype built with Python and PySide6.

## Current prototype

- Dark neon desktop interface.
- Add individual image and video files.
- Import media recursively from a folder.
- Mixed, photo-only and video-only playlist mode settings.
- Configure slideshow interval, shuffle and video mute preference.
- Remove selected items or clear the playlist.
- Automatically save and restore the media list and preferences.

Supported image extensions: PNG, JPG/JPEG, BMP, WEBP, GIF.  
Supported video extensions: MP4, MKV, MOV, WEBM, AVI, WMV, M4V.

## Requirements

- Windows 10/11
- Python 3.10 or newer
- pip

## Run

```powershell
py -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
python main.py
```

## Data location

The playlist and preferences are stored in:

`%APPDATA%\NEON-WALLPAPER\playlist.json`

## Development status

**Prototype 0.1.0 — interface and media-library foundation.**

This version does not yet render media as the actual Windows desktop wallpaper. The Apply, Pause and Stop controls are interface placeholders until the Windows desktop integration and media playback engine are implemented. The current UI does not claim that wallpaper playback is active.


## Native Windows 11 edition (C#)

A separate WPF project is available in [`windows-app/`](windows-app/README.md). It adds Windows 11 Mica/Acrylic system backdrops, rounded corners, and an adjustable whole-window opacity slider.

Run it on Windows 11 with the .NET 8 SDK:

```powershell
cd windows-app
dotnet restore
dotnet run
```

The Python prototype remains available in the repository root. The C# edition is the recommended direction for a Windows-integrated look.
