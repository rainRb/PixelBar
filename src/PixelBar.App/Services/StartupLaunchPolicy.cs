namespace PixelBar_App.Services;

internal static class StartupLaunchPolicy
{
    public static bool ShouldStartInTray(string[] args, bool silentStartup)
    {
        if (args.Contains("--show", StringComparer.OrdinalIgnoreCase))
            return false;
        return silentStartup || args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
    }
}
