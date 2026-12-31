using Microsoft.UI.Xaml;
using PixelBar_App.Services;
using PixelBar_App.Services.Lyrics;

namespace PixelBar_App;

public partial class App : Application
{
    public static MainWindow? MainWindowInstance { get; private set; }
    private SingleInstanceService? _singleInstance;

    public App()
    {
        InitializeComponent();
        if (LyricsPageSmokeTest.IsRequested)
            UnhandledException += LyricsPageSmokeTest.OnUnhandledException;
        AppSettingsService.Instance.Load();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (LyricsPageSmokeTest.IsRequested)
        {
            LyricsPageSmokeTest.Run();
            return;
        }

        if (Environment.GetCommandLineArgs().Contains("--resource-probe"))
        {
            AppSettingsService.Instance.Current.LyricsEnabled = true;
            LyricsSyncService.Instance.Start();
            _ = FinishResourceProbeAsync();
            return;
        }

        var launchArgs = Environment.GetCommandLineArgs()[1..];
        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.IsPrimary)
        {
            try
            {
                if (!StartupLaunchPolicy.ShouldStartInTray(launchArgs, false))
                    _singleInstance.NotifyPrimaryAsync().GetAwaiter().GetResult();
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine(error);
                MessageBoxW(IntPtr.Zero, "PixelBar 已在运行，但未能唤醒面板。请稍后重试，或双击托盘图标。", "PixelBar", 0x30);
            }
            _singleInstance.Dispose();
            _singleInstance = null;
            Exit();
            return;
        }

        var settings = AppSettingsService.Instance.Current;
        var startInTray = StartupLaunchPolicy.ShouldStartInTray(launchArgs, settings.SilentStartup);
        if (settings.RunAtStartup)
        {
            try { StartupRegistrationService.Apply(settings); }
            catch (Exception error) { System.Diagnostics.Debug.WriteLine(error); }
        }

        MainWindowInstance = new MainWindow();
        _singleInstance.StartListening(MainWindowInstance.DispatcherQueue, () => MainWindowInstance?.ShowFromTray());
        // 静默启动没有页面 Loaded，也要为歌词等后台功能完成设备选择。
        try { PixelBarService.Instance.EnsureDefaultDevice(); }
        catch (Exception error) { System.Diagnostics.Debug.WriteLine(error); }
        ClockTimeSyncService.Instance.Initialize();
        TrayIconService.Instance.Initialize(
            () => MainWindowInstance?.ShowFromTray(),
            () => MainWindowInstance?.RequestExit());

        if (startInTray)
        {
            try { MainWindowInstance.HideToTray(showNotification: false); }
            catch { MainWindowInstance.Activate(); }
        }
        else
            MainWindowInstance.Activate();

        LyricsSyncService.Instance.ApplySettings();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string message, string title, uint type);

    private static async Task FinishResourceProbeAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(100));
        LyricsSyncService.Instance.Stop();
        Application.Current.Exit();
    }

}
