namespace MathFirst.App.Services;

using System.Diagnostics;
using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using MathFirst.Application.Gameplay;
using AudioStream = Android.Media.Stream;

internal sealed class MauiCombatSoundDriver : ICyberDefensePcmOutput
{
    private const int PolicyPollMs = 100;
    private const int StallMs = 500;
    private const int MaxBufferBytes = CyberDefensePcmPlayback.MaximumNativeFrames * sizeof(short);
    private bool _focusReleaseFailed;

    public bool RequiresStableMusicMode => true;

    public void Play(CyberDefensePcmPlayback playback)
    {
        if (!PlayWithFocus(playback)) playback.Interrupt();
    }

    // Return true for a planned stop. Failures also invalidate a waiting handoff.
    private bool PlayWithFocus(CyberDefensePcmPlayback playback)
    {
        if (playback.IsClosed) return true;
        if (_focusReleaseFailed) return false;
        var context = global::Android.App.Application.Context;
        if (context.GetSystemService(Context.AudioService) is not AudioManager audio ||
            context.GetSystemService(Context.NotificationService) is not NotificationManager notifications ||
            !CanBeHeard(audio, notifications))
        {
            return false;
        }

        using var handler = new Handler(Looper.MainLooper!);
        using var callback = new FocusListener(playback);
        using var receiver = new PolicyReceiver(playback, audio, notifications);
        using var attributesBuilder = new AudioAttributes.Builder();
        attributesBuilder.SetUsage(AudioUsageKind.Game);
        attributesBuilder.SetContentType(playback.HasMusic ? AudioContentType.Music : AudioContentType.Sonification);
        using var attributes = attributesBuilder.Build();
        var gain = playback.HasMusic ? AudioFocus.Gain : AudioFocus.GainTransientMayDuck;
        AudioFocusRequestClass? focusRequest = null;
        bool hasFocus = false;
        bool receiverRegistered = false;
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                using var builder = new AudioFocusRequestClass.Builder(gain);
                builder.SetAudioAttributes(attributes!);
                builder.SetAcceptsDelayedFocusGain(false);
                builder.SetWillPauseWhenDucked(true);
                builder.SetOnAudioFocusChangeListener(callback, handler);
                focusRequest = builder.Build();
                hasFocus = audio.RequestAudioFocus(focusRequest!) == AudioFocusRequest.Granted;
            }
            else
            {
#pragma warning disable CS0618, CA1422 // Android 24–25 use legacy audio focus.
                hasFocus = audio.RequestAudioFocus(callback, AudioStream.Music, gain) == AudioFocusRequest.Granted;
#pragma warning restore CS0618, CA1422
            }

            if (!hasFocus) return false;
            if (playback.IsClosed) return true;
            using var filter = new IntentFilter(AudioManager.ActionAudioBecomingNoisy);
            filter.AddAction(AudioManager.RingerModeChangedAction);
            // Android 10+ restricts this broadcast to apps with DND access.
            if (!OperatingSystem.IsAndroidVersionAtLeast(29))
                filter.AddAction(NotificationManager.ActionInterruptionFilterChanged);
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
                context.RegisterReceiver(receiver, filter, ReceiverFlags.NotExported);
            else
                context.RegisterReceiver(receiver, filter);
            receiverRegistered = true;

            if (!CanBeHeard(audio, notifications)) return false;
            if (playback.IsClosed) return true;
            using var track = CreateTrack(attributes!);
            if (track is null) return false;
            try { return Pump(track, playback, audio, notifications); }
            finally
            {
                Quietly(track.Pause);
                Quietly(track.Flush);
                Quietly(track.Release);
            }
        }
        finally
        {
            if (receiverRegistered) Quietly(() => context.UnregisterReceiver(receiver));
            if (hasFocus && !ReleaseFocus(audio, focusRequest, callback))
            {
                // Ownership is uncertain. This adapter cannot safely request another focus lease.
                _focusReleaseFailed = true;
                playback.Interrupt();
            }
            if (focusRequest is not null) Quietly(focusRequest.Dispose);
        }
    }

    private static bool ReleaseFocus(AudioManager audio, AudioFocusRequestClass? request, FocusListener callback)
    {
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26) && request is not null)
                return audio.AbandonAudioFocusRequest(request) == AudioFocusRequest.Granted;
#pragma warning disable CS0618, CA1422 // Android 24–25 use legacy audio focus.
            return audio.AbandonAudioFocus(callback) == AudioFocusRequest.Granted;
#pragma warning restore CS0618, CA1422
        }
        catch { return false; }
    }

    private static AudioTrack? CreateTrack(AudioAttributes attributes)
    {
        int minimum = AudioTrack.GetMinBufferSize(CyberDefenseSoundClip.SampleRate, ChannelOut.Mono, Encoding.Pcm16bit);
        if (minimum <= 0 || minimum > MaxBufferBytes) return null;
        using var formatBuilder = new AudioFormat.Builder();
        formatBuilder.SetEncoding(Encoding.Pcm16bit);
        formatBuilder.SetSampleRate(CyberDefenseSoundClip.SampleRate);
        formatBuilder.SetChannelMask(ChannelOut.Mono);
        using var format = formatBuilder.Build();
        using var builder = new AudioTrack.Builder();
        builder.SetAudioAttributes(attributes);
        builder.SetAudioFormat(format!);
        builder.SetTransferMode(AudioTrackMode.Stream);
        builder.SetBufferSizeInBytes(Math.Max((minimum + 1) & ~1, CyberDefensePcmPlayback.QueueFrames * sizeof(short)));
        return builder.Build();
    }

    private static bool Pump(AudioTrack track, CyberDefensePcmPlayback playback, AudioManager audio,
        NotificationManager notifications)
    {
        if (playback.IsClosed) return true;
        if (track.State != AudioTrackState.Initialized) return false;
        int capacity = track.BufferSizeInFrames;
        if (capacity < CyberDefensePcmPlayback.BlockFrames ||
            capacity > CyberDefensePcmPlayback.MaximumNativeFrames) return false;
        int steadyQueue = Math.Min(capacity, CyberDefensePcmPlayback.QueueFrames);
        // API 24–30 may require a full device buffer before the playback head starts.
        int startQueue = capacity;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            startQueue = track.SetStartThresholdInFrames(steadyQueue);
            if (startQueue <= 0 || startQueue > capacity) return false;
            steadyQueue = Math.Max(steadyQueue, startQueue);
        }

        var buffer = new short[CyberDefensePcmPlayback.BlockFrames];
        var clock = Stopwatch.StartNew();
        long nextPolicyCheck = 0;
        long progressedAt = 0;
        long queueRevision = playback.QueueRevision;
        uint previousHead = 0;
        uint written = 0;
        int offset = 0;
        int remaining = 0;
        int? routeId = null;
        bool priming = true;
        track.Play();

        while (!playback.IsClosed)
        {
            long now = clock.ElapsedMilliseconds;
            if (now >= nextPolicyCheck)
            {
                if (track.PlayState != PlayState.Playing || !CanBeHeard(audio, notifications)) return false;
                using var route = track.RoutedDevice;
                if (route is null)
                {
                    if (routeId.HasValue || now >= StallMs) return false;
                }
                else
                {
                    if (routeId is { } known && known != route.Id) return false;
                    routeId = route.Id;
                }
                nextPolicyCheck = now + PolicyPollMs;
            }

            if (queueRevision != playback.QueueRevision)
            {
                queueRevision = playback.QueueRevision;
                track.Pause();
                track.Flush();
                written = previousHead = unchecked((uint)track.PlaybackHeadPosition);
                progressedAt = now;
                remaining = 0;
                priming = true;
                if (playback.IsClosed) return true;
                track.Play();
            }

            uint head = unchecked((uint)track.PlaybackHeadPosition);
            uint queued = unchecked(written - head);
            if (queued > capacity || now - progressedAt >= StallMs) return false;
            if (head != previousHead)
            {
                progressedAt = now;
                priming = false;
            }
            previousHead = head;
            if (queued == 0) priming = true;
            int available = (priming ? startQueue : steadyQueue) - (int)queued;

            if (remaining == 0 && (available >= buffer.Length || (priming && available > 0)))
            {
                remaining = Math.Min(available, buffer.Length);
                if (!playback.TryRender(buffer, remaining, queueRevision))
                {
                    remaining = 0;
                    continue;
                }
                offset = 0;
            }
            if (remaining > 0 && available > 0 && !playback.IsClosed && queueRevision == playback.QueueRevision)
            {
                int requested = Math.Min(remaining, available);
                int count = track.Write(buffer, offset, requested, WriteMode.NonBlocking);
                if (count < 0 || count > requested) return false;
                offset += count;
                remaining -= count;
                written = unchecked(written + (uint)count);
                if (count > 0)
                {
                    progressedAt = now;
                    continue;
                }
            }

            Thread.Sleep(8);
        }

        return true;
    }

    private static bool CanBeHeard(AudioManager audio, NotificationManager notifications) =>
        audio.RingerMode == RingerMode.Normal &&
        notifications.CurrentInterruptionFilter == InterruptionFilter.All &&
        !audio.IsStreamMute(AudioStream.Music) && audio.GetStreamVolume(AudioStream.Music) > 0;

    private static void Quietly(Action release)
    {
        try { release(); }
        catch { /* Continue releasing the remaining independent native resources. */ }
    }

    private sealed class FocusListener(CyberDefensePcmPlayback playback) : Java.Lang.Object,
        AudioManager.IOnAudioFocusChangeListener
    {
        public void OnAudioFocusChange(AudioFocus change)
        {
            if (change is AudioFocus.Loss or AudioFocus.LossTransient or AudioFocus.LossTransientCanDuck)
                playback.Interrupt();
        }
    }

    private sealed class PolicyReceiver(CyberDefensePcmPlayback playback, AudioManager audio,
        NotificationManager notifications) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            try
            {
                if (intent?.Action != AudioManager.ActionAudioBecomingNoisy && CanBeHeard(audio, notifications)) return;
            }
            catch { /* Missing policy information invalidates playback eligibility. */ }
            playback.Interrupt();
        }
    }
}
