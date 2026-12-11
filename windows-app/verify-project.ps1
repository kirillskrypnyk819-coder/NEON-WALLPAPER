$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

function Assert-Contains {
    param(
        [string]$RelativePath,
        [string]$Pattern,
        [string]$Description
    )

    $path = Join-Path $root $RelativePath
    if (-not (Test-Path $path)) {
        throw "Missing required file: $RelativePath"
    }

    $content = Get-Content -LiteralPath $path -Raw
    if ($content -notmatch $Pattern) {
        throw "FAILED: $Description ($RelativePath)"
    }

    Write-Host "[PASS] $Description" -ForegroundColor Green
}

Assert-Contains "MainWindow.xaml" 'ExtendsContentIntoTitleBar="True"' "FluentWindow backdrop prerequisite is enabled"
Assert-Contains "MainWindow.xaml" 'Background="Transparent"' "Window root allows the DWM material to show through"
Assert-Contains "MainWindow.xaml" '#[0-9A-Fa-f]{8}202538' "Main panels use alpha transparency"
Assert-Contains "MainWindow.xaml.cs" 'WindowBackdrop\.IsSupported' "Backdrop support is checked"
Assert-Contains "MainWindow.xaml.cs" 'WindowBackdrop\.ApplyBackdrop' "DWM backdrop is applied and verified"
Assert-Contains "MainWindow.xaml.cs" 'TitleBar_MouseLeftButtonDown' "Custom title bar drag behavior is wired"
Assert-Contains "MainWindow.xaml.cs" 'AdvancePlaylist' "Playlist scheduler is connected"
Assert-Contains "MainWindow.xaml.cs" 'ShuffleCheck\.IsChecked' "Shuffle setting is wired"
Assert-Contains "WallpaperWindow.xaml.cs" 'VideoSurface\.MediaPlayer = _player' "LibVLC is attached to the WPF video surface"
Assert-Contains "WallpaperWindow.xaml.cs" 'Player_EndReached' "Video completion advances the playlist"
Assert-Contains "DesktopWallpaperHost.cs" 'SetParent\(wallpaperHwnd, worker\)' "Wallpaper host is attached to the desktop layer"
Assert-Contains "NEON-WALLPAPER.csproj" 'LibVLCSharp\.WPF' "LibVLC WPF dependency is present"
Assert-Contains "NEON-WALLPAPER.csproj" 'VideoLAN\.LibVLC\.Windows' "Windows native VLC runtime is present"

Write-Host ""
Write-Host "All NEON-WALLPAPER project wiring checks passed." -ForegroundColor Cyan
