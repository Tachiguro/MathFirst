namespace MathFirst.App.Services;

using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using MathFirst.Application.Gameplay;
using AudioStream = Android.Media.Stream;

internal sealed class MauiCombatSoundDriver : ICyberDefenseSoundDriver
{
    public IDisposable? Start(CyberDefenseSoundCue cue)
    {
        var context = global::Android.App.Application.Context;
        if (context.GetSystemService(Context.AudioService) is not AudioManager audio ||
            context.GetSystemService(Context.NotificationService) is not NotificationManager notifications)
        {
            return null;
        }

        var playback = new Playback(context, audio, notifications);
        try
        {
            if (playback.TryStart(cue)) return playback;
        }
        catch
        {
            playback.Dispose();
            throw;
        }

        playback.Dispose();
        return null;
    }

    private sealed class Playback(Context context, AudioManager audio, NotificationManager notifications) : IDisposable
    {
        private readonly object _gate = new();
        private readonly Handler _handler = new(Looper.MainLooper!);
        private Callbacks? _callbacks;
        private AudioTrack? _track;
        private AudioFocusRequestClass? _focusRequest;
        private PolicyReceiver? _receiver;
        private bool _hasFocus;
        private bool _receiverRegistered;
        private bool _closed;

        private bool CanBeHeard() =>
            audio.RingerMode == RingerMode.Normal &&
            notifications.CurrentInterruptionFilter == InterruptionFilter.All &&
            !audio.IsStreamMute(AudioStream.Music) && audio.GetStreamVolume(AudioStream.Music) > 0;

        public bool TryStart(CyberDefenseSoundCue cue)
        {
            lock (_gate)
            {
                if (_closed || !CanBeHeard()) return false;
                _callbacks = new Callbacks(Dispose);
                using var attributesBuilder = new AudioAttributes.Builder();
                attributesBuilder.SetUsage(AudioUsageKind.Game);
                attributesBuilder.SetContentType(AudioContentType.Sonification);
                using var attributes = attributesBuilder.Build();

                if (OperatingSystem.IsAndroidVersionAtLeast(26))
                {
                    using var focusBuilder = new AudioFocusRequestClass.Builder(AudioFocus.GainTransientMayDuck);
                    focusBuilder.SetAudioAttributes(attributes!);
                    focusBuilder.SetAcceptsDelayedFocusGain(false);
                    focusBuilder.SetWillPauseWhenDucked(true);
                    focusBuilder.SetOnAudioFocusChangeListener(_callbacks, _handler);
                    _focusRequest = focusBuilder.Build();
                    _hasFocus = audio.RequestAudioFocus(_focusRequest!) == AudioFocusRequest.Granted;
                }
                else
                {
#pragma warning disable CS0618, CA1422 // Android 24–25 use the legacy focus API.
                    _hasFocus = audio.RequestAudioFocus(_callbacks, AudioStream.Music, AudioFocus.GainTransientMayDuck)
                        == AudioFocusRequest.Granted;
#pragma warning restore CS0618, CA1422
                }

                if (!_hasFocus) return false;

                var samples = CyberDefenseSoundClip.Synthesize(cue);
                using var formatBuilder = new AudioFormat.Builder();
                formatBuilder.SetEncoding(Encoding.Pcm16bit);
                formatBuilder.SetSampleRate(CyberDefenseSoundClip.SampleRate);
                formatBuilder.SetChannelMask(ChannelOut.Mono);
                using var format = formatBuilder.Build();
                using var trackBuilder = new AudioTrack.Builder();
                trackBuilder.SetAudioAttributes(attributes!);
                trackBuilder.SetAudioFormat(format!);
                trackBuilder.SetTransferMode(AudioTrackMode.Static);
                trackBuilder.SetBufferSizeInBytes(samples.Length * sizeof(short));
                _track = trackBuilder.Build();
                if (_track is null || _track.Write(samples, 0, samples.Length) != samples.Length) return false;
                _track.SetPlaybackPositionUpdateListener(_callbacks, _handler);
                _track.SetNotificationMarkerPosition(samples.Length);

                _receiver = new PolicyReceiver(OnPolicyChanged);
                using var filter = new IntentFilter(AudioManager.ActionAudioBecomingNoisy);
                filter.AddAction(AudioManager.RingerModeChangedAction);
                // Android 10+ restricts this broadcast to apps with DND access.
                if (!OperatingSystem.IsAndroidVersionAtLeast(29))
                    filter.AddAction(NotificationManager.ActionInterruptionFilterChanged);
                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                    context.RegisterReceiver(_receiver, filter, ReceiverFlags.NotExported);
                else
                    context.RegisterReceiver(_receiver, filter);
                _receiverRegistered = true;

                if (!CanBeHeard()) return false;
                _track.Play();
                return true;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_closed) return;
                _closed = true;

                Quietly(() => _track?.Release());
                Quietly(() => _track?.Dispose());
                if (_hasFocus) Quietly(AbandonFocus);
                if (_receiverRegistered) Quietly(() => context.UnregisterReceiver(_receiver!));
                Quietly(() => _receiver?.Dispose());
                Quietly(() => _focusRequest?.Dispose());
                Quietly(() => _callbacks?.Dispose());
                Quietly(_handler.Dispose);
            }
        }

        private void AbandonFocus()
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26) && _focusRequest is not null)
                audio.AbandonAudioFocusRequest(_focusRequest);
            else
#pragma warning disable CS0618, CA1422 // Android 24–25 use the legacy focus API.
                audio.AbandonAudioFocus(_callbacks);
#pragma warning restore CS0618, CA1422
        }

        private void OnPolicyChanged(Intent? intent)
        {
            try
            {
                if (intent?.Action != AudioManager.ActionAudioBecomingNoisy && CanBeHeard()) return;
            }
            catch { /* Missing policy information invalidates playback eligibility. */ }
            Dispose();
        }

        private static void Quietly(Action release)
        {
            try { release(); }
            catch { /* Continue releasing the remaining independent native resources. */ }
        }
    }

    private sealed class Callbacks(Action stop) : Java.Lang.Object,
        AudioManager.IOnAudioFocusChangeListener, AudioTrack.IOnPlaybackPositionUpdateListener
    {
        public void OnAudioFocusChange(AudioFocus change)
        {
            if (change is AudioFocus.Loss or AudioFocus.LossTransient or AudioFocus.LossTransientCanDuck) stop();
        }

        public void OnMarkerReached(AudioTrack? track) => stop();
        public void OnPeriodicNotification(AudioTrack? track) { }
    }

    private sealed class PolicyReceiver(Action<Intent?> changed) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent) => changed(intent);
    }
}
