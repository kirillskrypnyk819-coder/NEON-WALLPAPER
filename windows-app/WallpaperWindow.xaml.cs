using LibVLCSharp.Shared;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Interop;

namespace NeonWallpaper;

public partial class WallpaperWindow : System.Windows.Window, IDisposable
{
    private readonly LibVLC _libVlc;
    private readonly MediaPlayer _player;
    private Media? _currentMedia;
    private bool _disposed;

    public event EventHandler? MediaEnded;

    public WallpaperWindow()
    {
        InitializeComponent();

        // Give WPF a real desktop-sized surface before the HWND is attached to Explorer.
        Width = Math.Max(1, SystemParameters.VirtualScreenWidth);
        Height = Math.Max(1, SystemParameters.VirtualScreenHeight);
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;

        Core.Initialize();
        _libVlc = new LibVLC("--no-video-title-show");
        _player = new MediaPlayer(_libVlc);
        _player.EndReached += Player_EndReached;

        // LibVLCSharp requires the WPF VideoView to be loaded before assigning the player.
        VideoSurface.Loaded += (_, _) => VideoSurface.MediaPlayer = _player;
    }

    public void ShowOnDesktop()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(WallpaperWindow));

        // Force the native VLC view to load even when the first playlist item is a photo.
        VideoSurface.Visibility = Visibility.Visible;
        if (!IsVisible)
            Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        DesktopWallpaperHost.Attach(hwnd);
        UpdateLayout();

        if (VideoSurface.IsLoaded)
        {
            VideoSurface.MediaPlayer = _player;
            if (_currentMedia is null)
                VideoSurface.Visibility = Visibility.Collapsed;
        }
    }

    public void Play(MediaEntry entry, bool mute, int volume)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(WallpaperWindow));

        if (entry.Kind.Equals("ВИДЕО", StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(entry.Path))
                throw new FileNotFoundException("Видео не найдено.", entry.Path);

            WallpaperImage.Source = null;
            WallpaperImage.Visibility = Visibility.Collapsed;
            VideoSurface.Visibility = Visibility.Visible;

            _player.Mute = mute;
            _player.Volume = Math.Clamp(volume, 0, 100);
            _currentMedia?.Dispose();
            _currentMedia = new Media(_libVlc, new Uri(entry.Path));
            if (!_player.Play(_currentMedia))
                throw new InvalidOperationException("LibVLC не смог начать воспроизведение этого видео.");
        }
        else
        {
            if (!File.Exists(entry.Path))
                throw new FileNotFoundException("Изображение не найдено.", entry.Path);

            _player.Stop();
            _currentMedia?.Dispose();
            _currentMedia = null;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(Path.GetFullPath(entry.Path));
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bitmap.EndInit();
            bitmap.Freeze();

            VideoSurface.Visibility = Visibility.Collapsed;
            WallpaperImage.Source = bitmap;
            WallpaperImage.Visibility = Visibility.Visible;
        }
    }

    public void SetPaused(bool paused)
    {
        if (!_disposed && VideoSurface.Visibility == Visibility.Visible)
            _player.SetPause(paused);
    }

    public void SetMuted(bool muted)
    {
        if (!_disposed)
            _player.Mute = muted;
    }

    public void SetVolume(int volume)
    {
        if (!_disposed)
            _player.Volume = Math.Clamp(volume, 0, 100);
    }

    public void StopWallpaper()
    {
        if (_disposed)
            return;

        _player.Stop();
        _currentMedia?.Dispose();
        _currentMedia = null;
        Hide();
    }

    private void Player_EndReached(object? sender, EventArgs e)
    {
        // LibVLC raises EndReached on a native worker thread. Move UI work to WPF's dispatcher.
        _ = Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_disposed && IsVisible)
                MediaEnded?.Invoke(this, EventArgs.Empty);
        }));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _player.EndReached -= Player_EndReached;
        try { _player.Stop(); } catch { /* VLC may already be shutting down. */ }
        _currentMedia?.Dispose();
        _currentMedia = null;
        VideoSurface.MediaPlayer = null;
        _player.Dispose();
        _libVlc.Dispose();
    }

    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }
}
