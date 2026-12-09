namespace MathFirst.App.Services;

using MathFirst.Application.Gameplay;
using global::Windows.Media.Core;
using global::Windows.Media.Devices;
using global::Windows.Media.Playback;
using global::Windows.Storage.Streams;

internal sealed class MauiCombatSoundDriver : ICyberDefenseSoundDriver
{
    public IDisposable Start(CyberDefenseSoundCue cue)
    {
        var playback = new Playback();
        try
        {
            playback.Start(cue);
            return playback;
        }
        catch
        {
            playback.Dispose();
            throw;
        }
    }

    private sealed class Playback : IDisposable
    {
        private readonly object _gate = new();
        private readonly MediaPlayer _player = new();
        private MediaPlaybackSession? _session;
        private IRandomAccessStream? _stream;
        private MediaSource? _source;
        private bool _observesRoute;
        private volatile bool _hasPlayed;
        private int _closeRequested;
        private bool _closed;

        public void Start(CyberDefenseSoundCue cue)
        {
            lock (_gate)
            {
                _stream = CreateWaveStream(CyberDefenseSoundClip.Synthesize(cue));
                _source = MediaSource.CreateFromStream(_stream, "audio/wav");
                _player.AudioCategory = MediaPlayerAudioCategory.GameEffects;
                _player.CommandManager.IsEnabled = false;
                _player.MediaEnded += OnMediaEnded;
                _player.MediaFailed += OnMediaFailed;
                _session = _player.PlaybackSession;
                _session.PlaybackStateChanged += OnPlaybackStateChanged;
                MediaDevice.DefaultAudioRenderDeviceChanged += OnDefaultDeviceChanged;
                _observesRoute = true;
                _player.Source = _source;
                _player.Play();
            }
        }

        private static IRandomAccessStream CreateWaveStream(short[] samples)
        {
            var wave = new MemoryStream(44 + samples.Length * sizeof(short));
            using (var writer = new BinaryWriter(wave, System.Text.Encoding.ASCII, leaveOpen: true))
            {
                int dataBytes = samples.Length * sizeof(short);
                writer.Write("RIFF"u8);
                writer.Write(36 + dataBytes);
                writer.Write("WAVEfmt "u8);
                writer.Write(16); // PCM format chunk size
                writer.Write((short)1); // PCM
                writer.Write((short)1); // one channel
                writer.Write(CyberDefenseSoundClip.SampleRate);
                writer.Write(CyberDefenseSoundClip.SampleRate * sizeof(short));
                writer.Write((short)sizeof(short));
                writer.Write((short)16);
                writer.Write("data"u8);
                writer.Write(dataBytes);
                foreach (short sample in samples) writer.Write(sample);
            }
            wave.Position = 0;
            return wave.AsRandomAccessStream();
        }

        private void OnMediaEnded(MediaPlayer sender, object args) => RequestClose();
        private void OnMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args) => RequestClose();
        private void OnDefaultDeviceChanged(object sender, DefaultAudioRenderDeviceChangedEventArgs args) => RequestClose();

        private void OnPlaybackStateChanged(MediaPlaybackSession sender, object args)
        {
            try
            {
                var state = sender.PlaybackState;
                if (state == MediaPlaybackState.Playing) _hasPlayed = true;
                else if (_hasPlayed && state == MediaPlaybackState.Paused) RequestClose();
            }
            catch { RequestClose(); }
        }

        private void RequestClose()
        {
            // Close outside the native event callback, at most once.
            if (Interlocked.Exchange(ref _closeRequested, 1) == 0)
                ThreadPool.QueueUserWorkItem(static playback => playback.Dispose(), this, preferLocal: false);
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_closed) return;
                _closed = true;
                if (_observesRoute) Quietly(() => MediaDevice.DefaultAudioRenderDeviceChanged -= OnDefaultDeviceChanged);
                if (_session is not null) Quietly(() => _session.PlaybackStateChanged -= OnPlaybackStateChanged);
                Quietly(() => _player.MediaEnded -= OnMediaEnded);
                Quietly(() => _player.MediaFailed -= OnMediaFailed);
                Quietly(_player.Dispose);
                Quietly(() => _source?.Dispose());
                Quietly(() => _stream?.Dispose());
            }
        }

        private static void Quietly(Action release)
        {
            try { release(); }
            catch { /* Continue releasing the remaining independent native resources. */ }
        }
    }
}
