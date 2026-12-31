using System.Text.Json;
using PixelBar_App.Services.Lyrics;
using PixelBar.Sdk.Protocol;
using PixelBar.Sdk.Devices;

namespace PixelBar_App.Services;

public sealed class AppSettingsService
{
    public static AppSettingsService Instance { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _settingsPath;

    public AppSettings Current { get; private set; } = new();

    public event EventHandler? SettingsChanged;

    private AppSettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PixelBar");
        Directory.CreateDirectory(folder);
        _settingsPath = Path.Combine(folder, "settings.json");
        Load();
    }

    public void Load()
    {
        if (!File.Exists(_settingsPath))
        {
            Current = new AppSettings();
            return;
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            Current = ReadSettings(json);
        }
        catch
        {
            Current = new AppSettings();
        }

    }

    internal static AppSettings ReadSettings(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var settings = doc.RootElement.Deserialize<AppSettings>() ?? new AppSettings();
        // 旧版只有这两个开关同时开启时才会注册 --tray。
        if (doc.RootElement.ValueKind == JsonValueKind.Object &&
            !doc.RootElement.TryGetProperty(nameof(AppSettings.SilentStartup), out _))
            settings.SilentStartup = settings.RunAtStartup && settings.MinimizeToTrayOnClose;
        return settings;
    }

    public void Save(AppSettings settings)
    {
        Current = settings;
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(settings, JsonOptions));
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateRunAtStartup(bool enabled)
    {
        Current.RunAtStartup = enabled;
        Save(Current);
        StartupRegistrationService.Apply(Current);
    }

    public void UpdateAutoSyncClockOnStartup(bool enabled)
    {
        if (PixelBarUsbIds.IsA106(PixelBarService.Instance.SelectedDevicePath))
            Current.A106AutoSyncClockOnStartup = enabled;
        else
            Current.AutoSyncClockOnStartup = enabled;
        Save(Current);
    }

    public void UpdateSilentStartup(bool enabled)
    {
        Current.SilentStartup = enabled;
        Save(Current);
        if (Current.RunAtStartup)
            StartupRegistrationService.Apply(Current);
    }

    public void UpdateMinimizeToTrayOnClose(bool enabled)
    {
        Current.MinimizeToTrayOnClose = enabled;
        Save(Current);
    }

    public void CompleteWelcome()
    {
        Current.HasCompletedWelcome = true;
        Save(Current);
    }

    public void ResetWelcome()
    {
        Current.HasCompletedWelcome = false;
        Save(Current);
    }

    public void UpdateLyricsSettings(
        bool enabled,
        bool scrollLongLines,
        int timingOffsetMs,
        bool scrollRightToLeft,
        LyricsMusicProvider provider,
        string? qqLyricDirectory,
        string? netEaseLyricDirectory,
        LyricAnimation animation = LyricAnimation.BottomToTop)
    {
        Current.LyricsEnabled = enabled;
        Current.LyricsScrollLongLines = scrollLongLines;
        Current.LyricsTimingOffsetMs = timingOffsetMs;
        Current.LyricsScrollRightToLeft = scrollRightToLeft;
        if (PixelBarUsbIds.IsA106(PixelBarService.Instance.SelectedDevicePath))
            Current.A106LyricsAnimation = Enum.IsDefined(animation) ? animation : LyricAnimation.None;
        else
            Current.LyricsAnimation = Enum.IsDefined(animation) ? animation : LyricAnimation.BottomToTop;
        Current.LyricsProvider = provider;
        Current.QqMusicLyricDirectory = string.IsNullOrWhiteSpace(qqLyricDirectory) ? null : qqLyricDirectory.Trim();
        Current.NetEaseLyricDirectory = string.IsNullOrWhiteSpace(netEaseLyricDirectory) ? null : netEaseLyricDirectory.Trim();
        Save(Current);
        Lyrics.LyricsSyncService.Instance.ApplySettings();
    }
}
