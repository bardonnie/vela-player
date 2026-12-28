using Vela.Core;

namespace Vela.Platform;

/// <summary>Windows 系统媒体控制（音量浮层、锁屏、媒体键）。其他平台上为空实现。</summary>
public sealed class MediaControls
{
#if WINDOWS
    readonly global::Windows.Media.SystemMediaTransportControls? _c;
#endif
    readonly PlayerCore _core;

    public MediaControls(PlayerCore core, nint hwnd, Action<Action> post)
    {
        _core = core;
#if WINDOWS
        if (hwnd == 0) return;
        try
        {
            _c = global::Windows.Media.SystemMediaTransportControlsInterop.GetForWindow(hwnd);
            _c.IsPlayEnabled = _c.IsPauseEnabled = _c.IsNextEnabled = _c.IsPreviousEnabled = _c.IsStopEnabled = true;
            _c.ButtonPressed += (_, e) =>
            {
                var b = e.Button;
                post(() =>
                {
                    switch (b)
                    {
                        case global::Windows.Media.SystemMediaTransportControlsButton.Play: if (core.Paused) core.TogglePause(); break;
                        case global::Windows.Media.SystemMediaTransportControlsButton.Pause: if (!core.Paused) core.TogglePause(); break;
                        case global::Windows.Media.SystemMediaTransportControlsButton.Next: core.Next(); break;
                        case global::Windows.Media.SystemMediaTransportControlsButton.Previous: core.Previous(); break;
                        case global::Windows.Media.SystemMediaTransportControlsButton.Stop: core.Stop(); break;
                    }
                });
            };
            core.Changed += n => { if (n is "pause" or "idle-active" or "media-title" or "metadata" or "tracks") Update(); };
        }
        catch (Exception e) { Console.Error.WriteLine("SMTC unavailable: " + e.Message); }
#endif
    }

    void Update()
    {
#if WINDOWS
        if (_c == null) return;
        try
        {
            _c.IsEnabled = _core.HasFile;
            _c.PlaybackStatus = !_core.HasFile ? global::Windows.Media.MediaPlaybackStatus.Closed
                : _core.Paused ? global::Windows.Media.MediaPlaybackStatus.Paused : global::Windows.Media.MediaPlaybackStatus.Playing;
            var d = _c.DisplayUpdater;
            d.ClearAll();
            if (_core.IsAudioOnly)
            {
                d.Type = global::Windows.Media.MediaPlaybackType.Music;
                d.MusicProperties.Title = _core.Title;
                d.MusicProperties.Artist = _core.Metadata.FirstOrDefault(m => m.Key.Equals("artist", StringComparison.OrdinalIgnoreCase)).Value?.ToString() ?? "";
            }
            else { d.Type = global::Windows.Media.MediaPlaybackType.Video; d.VideoProperties.Title = _core.Title; }
            d.Update();
        }
        catch (Exception e) { Console.Error.WriteLine("SMTC: " + e.Message); }
#endif
    }
}
