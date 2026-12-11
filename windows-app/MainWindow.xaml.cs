using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace NeonWallpaper;

public partial class MainWindow : System.Windows.Window
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMSBT_MAINWINDOW = 2; // Mica
    private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic
    private readonly ObservableCollection<MediaEntry> _media = new();
    private readonly string _settingsPath = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NEON-WALLPAPER", "settings.json");
    private bool _loadingSettings;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif" };
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".mov", ".webm", ".avi", ".wmv", ".m4v" };

    public MainWindow()
    {
        InitializeComponent();
        MediaList.ItemsSource = _media;
        LoadSettings();
        UpdateCount();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyBackdrop();
        ApplyOpacity();
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => SaveSettings();

    private void ApplyBackdrop()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero) return;
            int dark = 1;
            int corners = DWMWCP_ROUND;
            int backdrop = BackdropCombo.SelectedIndex switch
            {
                1 => DWMSBT_TRANSIENTWINDOW,
                2 => 1, // Disable system backdrop
                _ => DWMSBT_MAINWINDOW
            };
            DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
            DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int));
            DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    private void ApplyOpacity()
    {
        Opacity = Math.Clamp(OpacitySlider.Value / 100.0, 0.0, 1.0);
        OpacityValue.Text = $"{OpacitySlider.Value:0}%";
    }

    private void Appearance_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingSettings && IsLoaded) ApplyBackdrop();
    }

    private void Opacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacityValue is not null) ApplyOpacity();
    }

    private void LibraryNav_Click(object sender, RoutedEventArgs e)
    {
        LibraryPage.Visibility = Visibility.Visible;
        SettingsPage.Visibility = Visibility.Collapsed;
        LibraryNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(85, 74, 133));
        SettingsNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(34, 40, 58));
    }

    private void SettingsNav_Click(object sender, RoutedEventArgs e)
    {
        LibraryPage.Visibility = Visibility.Collapsed;
        SettingsPage.Visibility = Visibility.Visible;
        SettingsNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(85, 74, 133));
        LibraryNav.Background = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(34, 40, 58));
    }

    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Multiselect = true,
            Filter = "Медиафайлы|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif;*.mp4;*.mkv;*.mov;*.webm;*.avi;*.wmv;*.m4v|Все файлы|*.*"
        };
        if (dialog.ShowDialog(this) == true) AddPaths(dialog.FileNames);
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
            try { AddPaths(Directory.EnumerateFiles(dialog.SelectedPath, "*", SearchOption.AllDirectories)); }
            catch (Exception ex) { System.Windows.MessageBox.Show(this, ex.Message, "Не удалось прочитать папку"); }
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
                if (!File.Exists(full) || (!ImageExtensions.Contains(ext) && !VideoExtensions.Contains(ext)) || !existing.Add(full))
                    continue;
                _media.Add(new MediaEntry
                {
                    Name = System.IO.Path.GetFileName(full),
                    Path = full,
                    Kind = ImageExtensions.Contains(ext) ? "ФОТО" : "ВИДЕО"
                });
                added++;
            }
            catch (Exception) { /* Skip invalid or inaccessible paths. */ }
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
        if (_media.Count == 0) return;
        if (System.Windows.MessageBox.Show(this, "Удалить все элементы из медиатеки?", "Очистить список",
                System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes) return;
        _media.Clear();
        UpdateCount();
        SaveSettings();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_media.Count == 0)
        {
            System.Windows.MessageBox.Show(this, "Сначала добавь фото или видео в медиатеку.", "Медиатека пуста");
            return;
        }
        System.Windows.MessageBox.Show(this,
            "Список медиа готов. Следующий этап — подключение видеодвижка и размещение окна обоев за значками рабочего стола Windows.",
            "Основа медиатеки готова");
    }

    private void Pause_Click(object sender, RoutedEventArgs e) =>
        StatusText.Text = "●  ПЛЕЕР ЕЩЁ НЕ ПОДКЛЮЧЁН";

    private void Stop_Click(object sender, RoutedEventArgs e) =>
        StatusText.Text = "●  ОСТАНОВЛЕНО";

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
                Mute = MuteCheck.IsChecked == true
            };
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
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
                        if (File.Exists(item.Path)) _media.Add(item);
                    BackdropCombo.SelectedIndex = Math.Clamp(data.Backdrop, 0, 2);
                    OpacitySlider.Value = Math.Clamp(data.Opacity, 0, 100);
                    ModeCombo.SelectedIndex = Math.Clamp(data.Mode, 0, 2);
                    IntervalBox.Text = Math.Clamp(data.Interval, 5, 3600).ToString();
                    ShuffleCheck.IsChecked = data.Shuffle;
                    MuteCheck.IsChecked = data.Mute;
                }
            }
        }
        catch (Exception)
        {
            StatusText.Text = "●  НАСТРОЙКИ СБРОШЕНЫ";
        }
        finally { _loadingSettings = false; }
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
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
    public double Opacity { get; set; } = 96;
    public int Mode { get; set; }
    public int Interval { get; set; } = 30;
    public bool Shuffle { get; set; }
    public bool Mute { get; set; } = true;
}
