using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace NeonWallpaper;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly ObservableCollection<MediaEntry> _media = new();
    private readonly string _settingsPath = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NEON-WALLPAPER", "settings.json");
    private readonly DispatcherTimer _slideTimer = new();
    private readonly Random _random = new();

    private WallpaperWindow? _wallpaperWindow;
    private List<MediaEntry> _playlist = new();
    private int _playlistIndex;
    private bool _isPaused;
    private bool _loadingSettings;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif" };
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".mov", ".webm", ".avi", ".wmv", ".m4v" };

    public MainWindow()
    {
        InitializeComponent();
        WindowCornerPreference = Wpf.Ui.Controls.WindowCornerPreference.Round;
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(
            Wpf.Ui.Appearance.ApplicationTheme.Dark,
            Wpf.Ui.Controls.WindowBackdropType.Acrylic,
            updateAccent: true);
        MediaList.ItemsSource = _media;

        _slideTimer.Tick += (_, _) => AdvancePlaylist();

        LoadSettings();
        UpdateCount();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyBackdrop();
        ApplyOpacity();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        SaveSettings();
        _slideTimer.Stop();

        if (_wallpaperWindow is not null)
        {
            _wallpaperWindow.StopWallpaper();
            _wallpaperWindow.Dispose();
            _wallpaperWindow.Close();
            _wallpaperWindow = null;
        }
    }

    private void ApplyBackdrop()
    {
        var backdrop = BackdropCombo.SelectedIndex switch
        {
            1 => Wpf.Ui.Controls.WindowBackdropType.Mica,
            2 => Wpf.Ui.Controls.WindowBackdropType.None,
            _ => Wpf.Ui.Controls.WindowBackdropType.Acrylic
        };

        try
        {
            if (backdrop == Wpf.Ui.Controls.WindowBackdropType.None)
            {
                WindowBackdropType = backdrop;
                StatusText.Text = "●  СИСТЕМНЫЙ МАТЕРИАЛ ВЫКЛЮЧЕН";
                return;
            }

            if (!Wpf.Ui.Controls.WindowBackdrop.IsSupported(backdrop))
            {
                WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
                StatusText.Text = "●  НУЖНА ПОДДЕРЖКА WINDOWS 11";
                return;
            }

            // FluentWindow applies the DWM backdrop from this property. This requires
            // ExtendsContentIntoTitleBar=true, set on the XAML root window.
            WindowBackdropType = backdrop;

            // Verify the actual DWM call instead of reporting success just because
            // the dependency property accepted the selected value.
            bool applied = Wpf.Ui.Controls.WindowBackdrop.ApplyBackdrop(this, backdrop);
            if (!applied)
            {
                WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
                StatusText.Text = "●  WINDOWS НЕ ПРИНЯЛА ЭФФЕКТ";
                return;
            }

            _ = Wpf.Ui.Controls.WindowBackdrop.RemoveTitlebarBackground(this);
            StatusText.Text = backdrop == Wpf.Ui.Controls.WindowBackdropType.Mica
                ? "●  MICA АКТИВЕН"
                : "●  ACRYLIC АКТИВЕН";
        }
        catch (Exception ex)
        {
            WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType.None;
            StatusText.Text = "●  НЕ УДАЛОСЬ ПРИМЕНИТЬ МАТЕРИАЛ";
            System.Diagnostics.Debug.WriteLine($"Backdrop error: {ex}");
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton != System.Windows.Input.MouseButton.Left)
            return;

        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
            return;
        }

        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void ApplyOpacity()
    {
        // This slider controls the whole app-window opacity, not the Acrylic material.
        Opacity = Math.Clamp(OpacitySlider.Value / 100.0, 0.85, 1.0);
        OpacityValue.Text = $"{OpacitySlider.Value:0}%";
    }

    private void Appearance_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingSettings && IsLoaded)
            ApplyBackdrop();
    }

    private void Opacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacityValue is not null)
            ApplyOpacity();
    }

    private void LibraryNav_Click(object sender, RoutedEventArgs e)
    {
        LibraryPage.Visibility = Visibility.Visible;
        SettingsPage.Visibility = Visibility.Collapsed;
        LibraryNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(160, 85, 74, 133));
        SettingsNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(70, 34, 40, 58));
    }

    private void SettingsNav_Click(object sender, RoutedEventArgs e)
    {
        LibraryPage.Visibility = Visibility.Collapsed;
        SettingsPage.Visibility = Visibility.Visible;
        SettingsNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(160, 85, 74, 133));
        LibraryNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(70, 34, 40, 58));
    }

    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Multiselect = true,
            Filter = "Медиафайлы|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif;*.mp4;*.mkv;*.mov;*.webm;*.avi;*.wmv;*.m4v|Все файлы|*.*"
        };
        if (dialog.ShowDialog(this) == true)
            AddPaths(dialog.FileNames);
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Выбери папку с фотографиями и видео",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            try
            {
                AddPaths(Directory.EnumerateFiles(dialog.SelectedPath, "*", SearchOption.AllDirectories));
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(this, ex.Message, "Не удалось прочитать папку");
            }
        }
    }

    private void AddPaths(IEnumerable<string> paths)
    {
        var existing = new HashSet<string>(_media.Select(x => x.Path), StringComparer.OrdinalIgnoreCase);
        int added = 0;

        foreach (var raw in paths)
        {
            try
            {
                var full = System.IO.Path.GetFullPath(raw);
                var ext = System.IO.Path.GetExtension(full);
                if (!File.Exists(full) ||
                    (!ImageExtensions.Contains(ext) && !VideoExtensions.Contains(ext)) ||
                    !existing.Add(full))
                    continue;

                _media.Add(new MediaEntry
                {
                    Name = System.IO.Path.GetFileName(full),
                    Path = full,
                    Kind = ImageExtensions.Contains(ext) ? "ФОТО" : "ВИДЕО"
                });
                added++;
            }
            catch (Exception)
            {
                // Skip invalid or inaccessible paths.
            }
        }

        UpdateCount();
        StatusText.Text = $"●  ДОБАВЛЕНО: {added}";
        SaveSettings();
    }

    private void RemoveSelected_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in MediaList.SelectedItems.Cast<MediaEntry>().ToArray())
            _media.Remove(item);

        UpdateCount();
        SaveSettings();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (_media.Count == 0)
            return;

        if (System.Windows.MessageBox.Show(this, "Удалить все элементы из медиатеки?", "Очистить список",
                System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) !=
            System.Windows.MessageBoxResult.Yes)
            return;

        _media.Clear();
        UpdateCount();
        SaveSettings();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        _playlist = BuildPlaylist();
        if (_playlist.Count == 0)
        {
            System.Windows.MessageBox.Show(this,
                "В медиатеке нет файлов, подходящих под выбранный режим воспроизведения.",
                "Нет подходящих обоев");
            return;
        }

        try
        {
            _wallpaperWindow ??= CreateWallpaperWindow();
            _playlistIndex = 0;
            _isPaused = false;
            PauseButton.Content = "Ⅱ  Пауза";

            _wallpaperWindow.ShowOnDesktop();
            PlayCurrent();
        }
        catch (Exception ex)
        {
            _slideTimer.Stop();
            _wallpaperWindow?.StopWallpaper();
            StatusText.Text = "●  НЕ УДАЛОСЬ ЗАПУСТИТЬ ОБОИ";
            System.Windows.MessageBox.Show(this,
                $"Не удалось запустить живые обои.\n\n{ex.Message}",
                "Ошибка запуска обоев");
        }
    }

    private WallpaperWindow CreateWallpaperWindow()
    {
        var window = new WallpaperWindow();
        window.MediaEnded += (_, _) =>
        {
            if (!_isPaused)
                AdvancePlaylist();
        };
        return window;
    }

    private List<MediaEntry> BuildPlaylist()
    {
        IEnumerable<MediaEntry> query = _media;

        if (ModeCombo.SelectedIndex == 1)
            query = query.Where(x => x.Kind == "ФОТО");
        else if (ModeCombo.SelectedIndex == 2)
            query = query.Where(x => x.Kind == "ВИДЕО");

        var result = query.ToList();

        if (ShuffleCheck.IsChecked == true)
        {
            for (int i = result.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }
        }

        return result;
    }

    private void PlayCurrent()
    {
        if (_wallpaperWindow is null || _playlist.Count == 0)
            return;

        var item = _playlist[_playlistIndex];
        _wallpaperWindow.Play(item, MuteCheck.IsChecked == true, (int)VolumeSlider.Value);

        if (item.Kind == "ФОТО")
        {
            int seconds = int.TryParse(IntervalBox.Text, out int value)
                ? Math.Clamp(value, 5, 3600)
                : 30;
            _slideTimer.Interval = TimeSpan.FromSeconds(seconds);
            if (!_isPaused)
                _slideTimer.Start();
        }
        else
        {
            // Videos advance when LibVLC raises EndReached, not on the photo timer.
            _slideTimer.Stop();
        }

        StatusText.Text = $"●  ОБОИ: {item.Name}";
    }

    private void AdvancePlaylist()
    {
        if (_isPaused || _playlist.Count == 0 || _wallpaperWindow is null)
            return;

        _slideTimer.Stop();
        _playlistIndex = (_playlistIndex + 1) % _playlist.Count;

        try
        {
            PlayCurrent();
        }
        catch (Exception ex)
        {
            StatusText.Text = "●  ОШИБКА ВОСПРОИЗВЕДЕНИЯ";
            System.Windows.MessageBox.Show(this, ex.Message, "Не удалось воспроизвести медиафайл");
            Stop_Click(this, new RoutedEventArgs());
        }
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (_wallpaperWindow is null || !_wallpaperWindow.IsVisible || _playlist.Count == 0)
            return;

        _isPaused = !_isPaused;
        _wallpaperWindow.SetPaused(_isPaused);

        if (_isPaused)
        {
            _slideTimer.Stop();
            PauseButton.Content = "▶  Продолжить";
            StatusText.Text = "●  ПАУЗА";
        }
        else
        {
            PauseButton.Content = "Ⅱ  Пауза";
            if (_playlist[_playlistIndex].Kind == "ФОТО")
                _slideTimer.Start();
            StatusText.Text = $"●  ОБОИ: {_playlist[_playlistIndex].Name}";
        }
    }

    private void Mute_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loadingSettings)
            _wallpaperWindow?.SetMuted(MuteCheck.IsChecked == true);
    }

    private void Volume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VolumeValue is not null)
            VolumeValue.Text = $"{VolumeSlider.Value:0}%";

        if (!_loadingSettings)
            _wallpaperWindow?.SetVolume((int)VolumeSlider.Value);
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _slideTimer.Stop();
        _wallpaperWindow?.StopWallpaper();
        _isPaused = false;
        PauseButton.Content = "Ⅱ  Пауза";
        StatusText.Text = "●  ОСТАНОВЛЕНО";
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        SaveSettings();
        StatusText.Text = "●  НАСТРОЙКИ СОХРАНЕНЫ";
    }

    private void UpdateCount() => CountText.Text = $"{_media.Count} элементов";

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_settingsPath)!);
            var data = new AppSettings
            {
                Media = _media.ToList(),
                Backdrop = BackdropCombo.SelectedIndex,
                Opacity = OpacitySlider.Value,
                Mode = ModeCombo.SelectedIndex,
                Interval = int.TryParse(IntervalBox.Text, out int n) ? Math.Clamp(n, 5, 3600) : 30,
                Shuffle = ShuffleCheck.IsChecked == true,
                Mute = MuteCheck.IsChecked == true,
                Volume = (int)VolumeSlider.Value
            };

            File.WriteAllText(_settingsPath,
                JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            StatusText.Text = "●  ОШИБКА СОХРАНЕНИЯ";
            System.Windows.MessageBox.Show(this, ex.Message, "Не удалось сохранить настройки");
        }
    }

    private void LoadSettings()
    {
        _loadingSettings = true;
        try
        {
            if (File.Exists(_settingsPath))
            {
                var data = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_settingsPath));
                if (data is not null)
                {
                    foreach (var item in data.Media ?? new())
                    {
                        if (File.Exists(item.Path))
                            _media.Add(item);
                    }

                    BackdropCombo.SelectedIndex = Math.Clamp(data.Backdrop, 0, 2);
                    OpacitySlider.Value = Math.Clamp(data.Opacity, 85, 100);
                    ModeCombo.SelectedIndex = Math.Clamp(data.Mode, 0, 2);
                    IntervalBox.Text = Math.Clamp(data.Interval, 5, 3600).ToString();
                    ShuffleCheck.IsChecked = data.Shuffle;
                    MuteCheck.IsChecked = data.Mute;
                    VolumeSlider.Value = Math.Clamp(data.Volume, 0, 100);
                }
            }
        }
        catch (Exception)
        {
            StatusText.Text = "●  НАСТРОЙКИ СБРОШЕНЫ";
        }
        finally
        {
            _loadingSettings = false;
        }
    }

}

public sealed class MediaEntry
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Kind { get; set; } = "";
}

public sealed class AppSettings
{
    public List<MediaEntry> Media { get; set; } = new();
    public int Backdrop { get; set; }
    public double Opacity { get; set; } = 100;
    public int Mode { get; set; }
    public int Interval { get; set; } = 30;
    public bool Shuffle { get; set; }
    public bool Mute { get; set; } = true;
    public int Volume { get; set; } = 50;
}
