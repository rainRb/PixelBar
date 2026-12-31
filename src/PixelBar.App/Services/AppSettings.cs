namespace PixelBar_App.Services;

using PixelBar_App.Services.Lyrics;
using PixelBar.Sdk.Protocol;
using PixelBar.Sdk.Devices;

public sealed class AppSettings
{
    public bool RunAtStartup { get; set; }

    public bool SilentStartup { get; set; }

    public bool MinimizeToTrayOnClose { get; set; }

    public bool HasCompletedWelcome { get; set; }

    public bool AutoSyncClockOnStartup { get; set; } = true;

    public bool LyricsEnabled { get; set; }

    public bool LyricsScrollLongLines { get; set; } = true;

    public LyricAnimation LyricsAnimation { get; set; } = LyricAnimation.BottomToTop;

    // 旧配置中的两个通用字段继续用于 A160，不能据此推断 A106 已经选择试用。
    public bool A106AutoSyncClockOnStartup { get; set; }
    public LyricAnimation A106LyricsAnimation { get; set; } = LyricAnimation.None;

    public bool AutoSyncFor(string? path) =>
        PixelBarUsbIds.IsA106(path) ? A106AutoSyncClockOnStartup : AutoSyncClockOnStartup;

    public LyricAnimation AnimationFor(string? path)
    {
        var legacy = PixelBarUsbIds.IsA106(path);
        var value = legacy ? A106LyricsAnimation : LyricsAnimation;
        return Enum.IsDefined(value) ? value : legacy ? LyricAnimation.None : LyricAnimation.BottomToTop;
    }

    /// <summary>相对歌词文件时间轴的偏移（毫秒）：&gt;0 早一些，&lt;0 晚一些。</summary>
    public int LyricsTimingOffsetMs { get; set; }

    /// <summary>长句滚动时是否从右向左（否则为左向右）。</summary>
    public bool LyricsScrollRightToLeft { get; set; }

    public LyricsMusicProvider LyricsProvider { get; set; } = LyricsMusicProvider.QqMusic;

    public string? QqMusicLyricDirectory { get; set; }

    public string? NetEaseLyricDirectory { get; set; }
}
