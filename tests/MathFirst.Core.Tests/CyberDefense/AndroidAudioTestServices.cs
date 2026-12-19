// Test services for the linked Android adapter. They expose inputs and callbacks without
// emulating Android's audio policy, audio output, or device routing.
namespace Android.App
{
    internal static class Application
    {
        [ThreadStatic]
        private static Content.Context? _context;

        public static Content.Context Context
        {
            get => _context ?? throw new InvalidOperationException("No test context is installed.");
            set => _context = value;
        }
    }

    public enum InterruptionFilter { All, Priority }

    internal sealed class NotificationManager
    {
        public const string ActionInterruptionFilterChanged = "test.interruption-filter-changed";
        public InterruptionFilter CurrentInterruptionFilter { get; set; }
    }
}

namespace Android.Content
{
    internal sealed class Context
    {
        public const string AudioService = "audio";
        public const string NotificationService = "notification";
        private BroadcastReceiver? _receiver;
        private IntentFilter? _filter;

        public Media.AudioManager Audio { get; } = new();
        public App.NotificationManager Notifications { get; } = new();
        public bool HasReceiver => _receiver is not null;

        public object? GetSystemService(string name) => name switch
        {
            AudioService => Audio,
            NotificationService => Notifications,
            _ => null
        };

        public void RegisterReceiver(BroadcastReceiver receiver, IntentFilter filter, ReceiverFlags flags = default)
        {
            _receiver = receiver;
            _filter = filter;
        }

        public void UnregisterReceiver(BroadcastReceiver receiver) => _receiver = null;

        public void SendBroadcast(string action)
        {
            if (_filter?.Actions.Contains(action) == true)
                _receiver?.OnReceive(this, new Intent(action));
        }
    }

    internal enum ReceiverFlags { NotExported }
    internal sealed record Intent(string Action);
    internal sealed class IntentFilter(string action) : IDisposable
    {
        public HashSet<string> Actions { get; } = [action];
        public void AddAction(string additionalAction) => Actions.Add(additionalAction);
        public void Dispose() { }
    }

    internal abstract class BroadcastReceiver : Java.Lang.Object
    {
        public abstract void OnReceive(Context? context, Intent? intent);
    }
}

namespace Android.Media
{
    public enum RingerMode { Normal, Silent, Vibrate }
    public enum AudioFocus { Gain, GainTransientMayDuck, Loss, LossTransient, LossTransientCanDuck }
    internal enum AudioFocusRequest { Granted, Failed }
    internal enum AudioUsageKind { Unknown, Game }
    internal enum AudioContentType { Music, Sonification }
    internal enum Stream { Music }
    internal enum ChannelOut { Mono }
    internal enum Encoding { Pcm16bit }
    internal enum AudioTrackMode { Stream }
    internal enum AudioTrackState { Initialized }
    internal enum PlayState { Playing }
    internal enum WriteMode { NonBlocking }

    internal sealed class AudioManager
    {
        public const string ActionAudioBecomingNoisy = "test.audio-becoming-noisy";
        public const string RingerModeChangedAction = "test.ringer-mode-changed";
        public RingerMode RingerMode { get; set; }
        public bool MusicMuted { get; set; }
        public int MusicVolume { get; set; } = 5;
        public bool GrantFocus { get; set; } = true;
        public int FocusRequests { get; private set; }
        public int FocusReleases { get; private set; }
        public Action? OnFocusRequested { get; set; }
        private IOnAudioFocusChangeListener? _listener;

        public bool IsStreamMute(Stream stream) => MusicMuted;
        public int GetStreamVolume(Stream stream) => MusicVolume;

        public AudioFocusRequest RequestAudioFocus(IOnAudioFocusChangeListener listener, Stream stream, AudioFocus gain)
        {
            FocusRequests++;
            OnFocusRequested?.Invoke();
            if (!GrantFocus) return AudioFocusRequest.Failed;
            _listener = listener;
            return AudioFocusRequest.Granted;
        }

        public AudioFocusRequest AbandonAudioFocus(IOnAudioFocusChangeListener listener)
        {
            _listener = null;
            FocusReleases++;
            return AudioFocusRequest.Granted;
        }

        public void SendFocusChange(AudioFocus focus) => _listener?.OnAudioFocusChange(focus);
        public AudioFocusRequest RequestAudioFocus(AudioFocusRequestClass request) => throw new NotSupportedException();
        public AudioFocusRequest AbandonAudioFocusRequest(AudioFocusRequestClass request) => throw new NotSupportedException();

        public interface IOnAudioFocusChangeListener
        {
            void OnAudioFocusChange(AudioFocus change);
        }
    }

    internal sealed class AudioFocusRequestClass : Java.Lang.Object
    {
        public sealed class Builder(AudioFocus gain) : Java.Lang.Object
        {
            public AudioFocusRequestClass Build() => throw new NotSupportedException($"Native request: {gain}");
            public void SetAudioAttributes(AudioAttributes attributes) { }
            public void SetAcceptsDelayedFocusGain(bool acceptsDelayedGain) { }
            public void SetWillPauseWhenDucked(bool pauseWhenDucked) { }
            public void SetOnAudioFocusChangeListener(AudioManager.IOnAudioFocusChangeListener listener, OS.Handler handler) { }
        }
    }

    internal sealed class AudioAttributes : Java.Lang.Object
    {
        public AudioUsageKind Usage { get; private init; }

        public sealed class Builder : Java.Lang.Object
        {
            private AudioUsageKind _usage;
            public void SetUsage(AudioUsageKind usage) => _usage = usage;
            public void SetContentType(AudioContentType contentType) { }
            public AudioAttributes Build() => new() { Usage = _usage };
        }
    }

    internal sealed class AudioFormat : Java.Lang.Object
    {
        public sealed class Builder : Java.Lang.Object
        {
            public void SetEncoding(Encoding encoding) { }
            public void SetSampleRate(int sampleRate) { }
            public void SetChannelMask(ChannelOut channels) { }
            public AudioFormat Build() => new();
        }
    }

    internal sealed class AudioTrack(AudioAttributes attributes, int bufferSizeInBytes) : Java.Lang.Object
    {
        [ThreadStatic]
        private static Action<AudioTrack>? _onPlay;
        public static Action<AudioTrack>? OnPlay { set => _onPlay = value; }

        public AudioUsageKind Usage => attributes.Usage;
        public AudioTrackState State => AudioTrackState.Initialized;
        public PlayState PlayState => PlayState.Playing;
        public int BufferSizeInFrames => bufferSizeInBytes / sizeof(short);
        public int PlaybackHeadPosition { get; private set; }
        public AudioDeviceInfo RoutedDevice => new();
        public Action? OnWrite { get; set; }

        public static int GetMinBufferSize(int rate, ChannelOut channels, Encoding encoding) => 960;
        public int SetStartThresholdInFrames(int frames) => throw new NotSupportedException();
        public void Play() => _onPlay?.Invoke(this);
        public void Pause() { }
        public void Flush() { }
        public void Release() { }

        public int Write(short[] buffer, int offset, int count, WriteMode mode)
        {
            OnWrite?.Invoke();
            PlaybackHeadPosition += count;
            return count;
        }

        public sealed class Builder : Java.Lang.Object
        {
            private AudioAttributes? _attributes;
            private int _bufferSizeInBytes;
            public void SetAudioAttributes(AudioAttributes attributes) => _attributes = attributes;
            public void SetAudioFormat(AudioFormat format) { }
            public void SetTransferMode(AudioTrackMode transferMode) { }
            public void SetBufferSizeInBytes(int size) => _bufferSizeInBytes = size;
            public AudioTrack Build() => new(_attributes!, _bufferSizeInBytes);
        }
    }

    internal sealed class AudioDeviceInfo : Java.Lang.Object
    {
        public int Id => 1;
    }
}

namespace Android.OS
{
    internal sealed class Looper
    {
        public static Looper MainLooper { get; } = new();
    }

    internal sealed class Handler : Java.Lang.Object
    {
        public Handler(Looper looper) { }
    }
}

namespace Java.Lang
{
    internal class Object : IDisposable
    {
        public void Dispose() { }
    }
}
