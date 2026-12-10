namespace MathFirst.Application.Gameplay;

public interface ICyberDefensePcmOutput
{
    // Outputs that bind native policy to the initial music mode must reopen when it changes.
    bool RequiresStableMusicMode => false;

    // Called on one background worker. Return after all native resources are released.
    void Play(CyberDefensePcmPlayback playback);
}

public sealed class CyberDefenseAudioDriver(ICyberDefensePcmOutput output) : ICyberDefenseSoundDriver, IDisposable
{
    private readonly object _gate = new();
    private CyberDefensePcmPlayback? _current;
    private CyberDefensePcmPlayback? _playing;
    private CyberDefenseMusicScene? _requestedMusic;
    private bool _suppressMusic;
    private bool _workerRunning;
    private bool _disposed;
    private long _interruption;
    private long _victory;

    public long InterruptionRevision => Volatile.Read(ref _interruption);

    public IDisposable? Start(CyberDefenseSoundCue cue) => Start(cue, InterruptionRevision);

    public IDisposable? Start(CyberDefenseSoundCue cue, long revision)
    {
        lock (_gate)
        {
            if (_disposed || revision != _interruption) return null;
            var lease = new CueLease(this, cue);
            var plan = _current?.Plan ?? new MixPlan();
            Publish(plan with
            {
                Cue = lease,
                QueueRevision = QueueRevisionAfterCueChange(plan)
            });
            return lease;
        }
    }

    public void SetMusic(CyberDefenseMusicScene? scene)
    {
        lock (_gate)
        {
            if (_disposed || scene == _requestedMusic) return;
            _requestedMusic = scene;
            if (!scene.HasValue) _suppressMusic = false;
            if (_suppressMusic) return;

            var plan = _current?.Plan ?? new MixPlan();
            Publish(plan with
            {
                Music = scene,
                Victory = scene.HasValue ? plan.Victory : 0,
                QueueRevision = scene.HasValue ? plan.QueueRevision : plan.QueueRevision + 1,
                MusicRevision = scene.HasValue ? plan.MusicRevision : plan.MusicRevision + 1
            });
        }
    }

    public void PlayVictory(long revision)
    {
        lock (_gate)
        {
            if (revision == _interruption && _current?.Plan is { Music: not null } plan)
                Publish(plan with { Victory = ++_victory });
        }
    }

    private void CancelCue(CueLease lease)
    {
        lock (_gate)
        {
            if (_current?.Plan is { } plan && ReferenceEquals(plan.Cue, lease))
                Publish(plan with { Cue = null, QueueRevision = QueueRevisionAfterCueChange(plan) });
        }
    }

    private static long QueueRevisionAfterCueChange(MixPlan plan) =>
        plan.Cue is { IsDrained: false } ? plan.QueueRevision + 1 : plan.QueueRevision;

    // All publication is serialized. Native code and synthesis run outside this lock.
    private void Publish(MixPlan plan)
    {
        if (plan.Cue is null && !plan.Music.HasValue)
        {
            CloseCurrent();
            return;
        }

        if (_current is { } playback)
        {
            if (output.RequiresStableMusicMode && playback.HasMusic != plan.Music.HasValue)
            {
                playback.Close();
                _current = playback.Reopen(plan);
            }
            else
            {
                playback.Plan = plan;
            }
            return;
        }

        _current = new CyberDefensePcmPlayback(plan, Interrupt);
        if (_workerRunning) return;
        _workerRunning = true;
        _ = Task.Factory.StartNew(Drain, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    private void Drain()
    {
        while (true)
        {
            CyberDefensePcmPlayback playback;
            lock (_gate)
            {
                if (_current is not { } current)
                {
                    _workerRunning = false;
                    return;
                }
                _playing = playback = current;
            }

            try
            {
                if (!playback.IsClosed) output.Play(playback);
            }
            catch { Interrupt(playback); }
            finally
            {
                lock (_gate)
                {
                    _playing = null;
                    if (ReferenceEquals(_current, playback)) InvalidateCurrent();
                }
            }
        }
    }

    private void Interrupt(CyberDefensePcmPlayback playback)
    {
        lock (_gate)
        {
            if (_current is not { } current) return;
            // Until native teardown returns, the retiring owner can still lose focus or its route.
            if (ReferenceEquals(current, playback) ||
                (ReferenceEquals(_playing, playback) && current.Continues(playback)))
                InvalidateCurrent();
        }
    }

    private void InvalidateCurrent()
    {
        Interlocked.Increment(ref _interruption);
        // After policy loss or I/O failure, retry ambience only after an explicit exit and re-entry.
        _suppressMusic = _requestedMusic.HasValue;
        CloseCurrent();
    }

    private void CloseCurrent()
    {
        _current?.Close();
        _current = null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            CloseCurrent();
        }
    }

    internal sealed class CueLease(CyberDefenseAudioDriver owner, CyberDefenseSoundCue cue) : IDisposable
    {
        private int _drained;
        public CyberDefenseSoundCue Cue { get; } = cue;
        public bool IsDrained => Volatile.Read(ref _drained) != 0;
        public void MarkDrained() => Volatile.Write(ref _drained, 1);
        public void Dispose() => owner.CancelCue(this);
    }

    internal sealed record MixPlan(CueLease? Cue = null, CyberDefenseMusicScene? Music = null,
        long Victory = 0, long QueueRevision = 0, long MusicRevision = 0);
}

public sealed class CyberDefensePcmPlayback
{
    public const int BlockFrames = 480;
    public const int QueueFrames = 2 * BlockFrames;
    public const int MaximumNativeFrames = CyberDefenseSoundClip.SampleRate / 4;

    private CyberDefenseAudioDriver.MixPlan _plan;
    private readonly Action<CyberDefensePcmPlayback> _invalidate;
    private readonly CyberDefensePcmMixer _mixer;
    private int _closed;

    internal CyberDefensePcmPlayback(CyberDefenseAudioDriver.MixPlan plan, Action<CyberDefensePcmPlayback> invalidate,
        CyberDefensePcmMixer? mixer = null)
    {
        _plan = plan;
        _invalidate = invalidate;
        _mixer = mixer ?? new();
        HasMusic = plan.Music.HasValue;
    }

    internal CyberDefenseAudioDriver.MixPlan Plan
    {
        get => Volatile.Read(ref _plan);
        set => Volatile.Write(ref _plan, value);
    }

    public long QueueRevision => Plan.QueueRevision;
    public bool HasMusic { get; }
    public bool IsClosed => Volatile.Read(ref _closed) != 0;
    internal void Close() => Volatile.Write(ref _closed, 1);
    // Only the worker can render. It finishes the old output before sharing this cursor with its replacement.
    internal CyberDefensePcmPlayback Reopen(CyberDefenseAudioDriver.MixPlan plan) => new(plan, _invalidate, _mixer);
    internal bool Continues(CyberDefensePcmPlayback other) => ReferenceEquals(_mixer, other._mixer);
    public void Interrupt() => _invalidate(this);

    // Called only by the owning output. A preference change while rendering invalidates the block.
    public bool TryRender(short[] buffer, int frames, long queueRevision)
    {
        var plan = Plan;
        if (IsClosed || plan.QueueRevision != queueRevision) return false;
        _mixer.Render(buffer.AsSpan(0, frames), plan);
        return !IsClosed && QueueRevision == queueRevision;
    }
}
