namespace MathFirst.Core.Tests.CyberDefense;

using Android.App;
using Android.Content;
using Android.Media;
using MathFirst.App.Services;
using MathFirst.Application.Gameplay;

public sealed class AndroidGameAudioEligibilityTests
{
    [Theory]
    [InlineData(RingerMode.Normal, InterruptionFilter.All)]
    [InlineData(RingerMode.Silent, InterruptionFilter.All)]
    [InlineData(RingerMode.Vibrate, InterruptionFilter.All)]
    [InlineData(RingerMode.Normal, InterruptionFilter.Priority)]
    public async Task AvailableGameMediaCanStart(RingerMode ringer, InterruptionFilter filter)
    {
        using var session = new PlaybackSession();
        session.Context.Audio.RingerMode = ringer;
        session.Context.Notifications.CurrentInterruptionFilter = filter;

        await session.PlayAsync();

        Assert.Equal(1, session.Writes);
        Assert.Equal(1, session.Context.Audio.FocusRequests);
        Assert.Equal(0, session.Driver.InterruptionRevision);
    }

    [Theory]
    [InlineData(true, 5, InterruptionFilter.All)]
    [InlineData(true, 5, InterruptionFilter.Priority)]
    [InlineData(false, 0, InterruptionFilter.All)]
    public async Task ReportedMediaMuteOrZeroVolumeRejectsPlaybackBeforeFocus(bool muted, int volume,
        InterruptionFilter filter)
    {
        using var session = new PlaybackSession();
        session.Context.Audio.MusicMuted = muted;
        session.Context.Audio.MusicVolume = volume;
        session.Context.Notifications.CurrentInterruptionFilter = filter;

        await session.PlayAsync();

        Assert.Equal(0, session.Writes);
        Assert.Equal(0, session.Context.Audio.FocusRequests);
        Assert.Equal(1, session.Driver.InterruptionRevision);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RingerAndDndTransitionsKeepAvailableGameMediaEligible(bool duringFocusRequest)
    {
        using var session = new PlaybackSession();
        void ChangePolicy()
        {
            session.Context.Audio.RingerMode = RingerMode.Vibrate;
            session.Context.Notifications.CurrentInterruptionFilter = InterruptionFilter.Priority;
            session.Context.SendBroadcast(AudioManager.RingerModeChangedAction);
            session.Context.SendBroadcast(NotificationManager.ActionInterruptionFilterChanged);
        }

        if (duringFocusRequest) session.Context.Audio.OnFocusRequested = ChangePolicy;
        else session.OnTrackPlaying = ChangePolicy;

        await session.PlayAsync();

        Assert.Equal(1, session.Writes);
        Assert.Equal(1, session.Context.Audio.FocusReleases);
        Assert.Equal(0, session.Driver.InterruptionRevision);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MediaMuteAfterFocusOrInThePlaybackLoopInvalidatesTheLease(bool duringFocusRequest)
    {
        using var session = new PlaybackSession();
        void MuteMedia() => session.Context.Audio.MusicMuted = true;
        if (duringFocusRequest) session.Context.Audio.OnFocusRequested = MuteMedia;
        else session.OnTrackPlaying = MuteMedia;

        await session.PlayAsync();

        Assert.Equal(0, session.Writes);
        Assert.Equal(1, session.Context.Audio.FocusReleases);
        Assert.Equal(1, session.Driver.InterruptionRevision);
    }

    [Fact]
    public async Task DeniedFocusRejectsPlaybackWithoutReleasingAnUnownedLease()
    {
        using var session = new PlaybackSession();
        session.Context.Audio.GrantFocus = false;

        await session.PlayAsync();

        Assert.Equal(0, session.Writes);
        Assert.Equal(1, session.Context.Audio.FocusRequests);
        Assert.Equal(0, session.Context.Audio.FocusReleases);
        Assert.Equal(1, session.Driver.InterruptionRevision);
    }

    [Theory]
    [InlineData(AudioFocus.Loss)]
    [InlineData(AudioFocus.LossTransient)]
    [InlineData(AudioFocus.LossTransientCanDuck)]
    [InlineData(null)]
    public async Task FocusLossOrNoisyRouteInvalidatesTheCurrentLease(AudioFocus? loss)
    {
        using var session = new PlaybackSession();
        session.OnFirstWrite = playback =>
        {
            if (loss is { } focus) session.Context.Audio.SendFocusChange(focus);
            else session.Context.SendBroadcast(AudioManager.ActionAudioBecomingNoisy);
            Assert.True(playback.IsClosed);
        };

        await session.PlayAsync();

        Assert.Equal(1, session.Writes);
        Assert.Equal(1, session.Context.Audio.FocusReleases);
        Assert.Equal(1, session.Driver.InterruptionRevision);
        Assert.Null(session.Driver.Start(CyberDefenseSoundCue.Hit, revision: 0));
    }

    private sealed class PlaybackSession : ICyberDefensePcmOutput, IDisposable
    {
        private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public PlaybackSession() => Driver = new(this);

        public CyberDefenseAudioDriver Driver { get; }
        public Context Context { get; } = new();
        public int Writes { get; private set; }
        public Action? OnTrackPlaying { get; set; }
        public Action<CyberDefensePcmPlayback>? OnFirstWrite { get; set; }

        public async Task PlayAsync()
        {
            Driver.SetMusic(CyberDefenseMusicScene.Normal);
            await _completed.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(Context.HasReceiver);
        }

        public void Play(CyberDefensePcmPlayback playback)
        {
            global::Android.App.Application.Context = Context;
            AudioTrack.OnPlay = track =>
            {
                Assert.Equal(AudioUsageKind.Game, track.Usage);
                OnTrackPlaying?.Invoke();
                track.OnWrite = () =>
                {
                    Writes++;
                    OnFirstWrite?.Invoke(playback);
                    Driver.SetMusic(null);
                };
            };
            try
            {
                new MauiCombatSoundDriver().Play(playback);
                _completed.SetResult();
            }
            catch (Exception error)
            {
                _completed.SetException(error);
                throw;
            }
            finally
            {
                AudioTrack.OnPlay = null;
            }
        }

        public void Dispose() => Driver.Dispose();
    }
}
