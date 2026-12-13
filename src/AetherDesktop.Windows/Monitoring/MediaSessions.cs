using System.Threading.Channels;
using Windows.Media.Control;

namespace AetherDesktop.Windows.Monitoring;

public enum TransportAction { Previous, Toggle, Next }
public sealed record Playback(string Title, string Artist, bool Playing, bool Previous, bool Toggle, bool Next);

public sealed class MediaSessions
{
    private readonly Channel<bool> updates = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
    private volatile GlobalSystemMediaTransportControlsSession? session;

    public async Task ListenAsync(Action<Playback?> report, CancellationToken token)
    {
        var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask(token);
        manager.CurrentSessionChanged += SessionChanged;
        try
        {
            updates.Writer.TryWrite(true);
            await foreach (var _ in updates.Reader.ReadAllAsync(token))
            {
                var current = manager.GetCurrentSession();
                if (!ReferenceEquals(session, current))
                {
                    Detach();
                    session = current;
                    if (current != null)
                    {
                        current.MediaPropertiesChanged += TrackChanged;
                        current.PlaybackInfoChanged += StateChanged;
                    }
                }
                if (current == null) { report(null); continue; }
                try
                {
                    var track = await current.TryGetMediaPropertiesAsync().AsTask(token);
                    var info = current.GetPlaybackInfo();
                    var controls = info.Controls;
                    report(new(track?.Title ?? "", track?.Artist ?? "",
                        info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                        controls.IsPreviousEnabled, controls.IsPlayPauseToggleEnabled, controls.IsNextEnabled));
                }
                catch (Exception) when (!token.IsCancellationRequested) { report(null); }
            }
        }
        finally
        {
            manager.CurrentSessionChanged -= SessionChanged;
            Detach();
        }
    }

    public async Task<bool> SendAsync(TransportAction action, CancellationToken token)
    {
        var current = session;
        if (current == null) return false;
        var result = action switch
        {
            TransportAction.Previous => await current.TrySkipPreviousAsync().AsTask(token),
            TransportAction.Next => await current.TrySkipNextAsync().AsTask(token),
            _ => await current.TryTogglePlayPauseAsync().AsTask(token)
        };
        updates.Writer.TryWrite(true);
        return result;
    }

    private void SessionChanged(GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args) => updates.Writer.TryWrite(true);
    private void TrackChanged(GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args) => updates.Writer.TryWrite(true);
    private void StateChanged(GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args) => updates.Writer.TryWrite(true);

    private void Detach()
    {
        if (session is not { } current) return;
        session = null;
        current.MediaPropertiesChanged -= TrackChanged;
        current.PlaybackInfoChanged -= StateChanged;
    }
}
