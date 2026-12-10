namespace MathFirst.Application.Gameplay;

using MathFirst.Application.Persistence;
using MathFirst.Application.Practice;

public enum CyberDefenseSoundCue
{
    Hit,
    CriticalHit,
    Damage,
    Shield,
    ShieldAndDamage,
    EnemyDefeat,
    BossDefeat
}

public interface ICyberDefenseSoundDriver
{
    // The lease owns only this cue. Disposing it never changes the music lane.
    IDisposable? Start(CyberDefenseSoundCue cue);
    long InterruptionRevision => 0;
    IDisposable? Start(CyberDefenseSoundCue cue, long revision) =>
        revision == InterruptionRevision ? Start(cue) : null;
    void SetMusic(CyberDefenseMusicScene? scene) { }
    void PlayVictory(long revision) { }
}

public enum CyberDefenseMusicScene { Normal, Boss }

public sealed class CyberDefenseSoundFeedback : IDisposable
{
    private readonly TrainingSession _session;
    private readonly ICyberDefenseSoundPreferences _preferences;
    private readonly ICyberDefenseSoundDriver? _driver;
    private readonly TimeProvider _clock;
    private readonly object _gate = new();
    private Submission? _pending;
    private IDisposable? _playback;
    private ITimer? _expiry;
    private CyberDefenseMusicScene? _scene;
    private long _soundRevision;
    private long _musicRevision;
    private bool _disposed;

    public CyberDefenseSoundFeedback(
        TrainingSession session,
        ICyberDefenseSoundPreferences preferences,
        ICyberDefenseSoundDriver? driver,
        TimeProvider clock)
    {
        _session = session;
        _preferences = preferences;
        _driver = driver;
        _clock = clock;
        _session.AppForegroundStateChanged += OnForegroundChanged;
    }

    public sealed class Submission
    {
        internal Submission(string id, long interruption, long? sound, long? music)
        {
            Id = id;
            InterruptionRevision = interruption;
            SoundRevision = sound;
            MusicRevision = music;
        }

        internal string Id { get; }
        internal long InterruptionRevision { get; }
        internal long? SoundRevision { get; }
        internal long? MusicRevision { get; }
    }

    public bool IsEnabled => _preferences.GetSoundEffectsEnabled();
    public bool IsMusicEnabled => _preferences.GetMusicEnabled();

    public void SetMusicEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (!enabled)
            {
                _musicRevision++;
                ApplyMusic(null);
            }
            _preferences.SetMusicEnabled(enabled);
            if (enabled && IsForeground) ApplyMusic(_scene);
        }
    }

    public void UpdateAmbience(CyberDefenseMusicScene? scene)
    {
        lock (_gate)
        {
            var next = IsForeground ? scene : null;
            if (_scene.HasValue && !next.HasValue) _musicRevision++;
            _scene = next;
            ApplyMusic(MusicIsAvailable() ? _scene : null);
        }
    }

    // Call at accepted user input, before any asynchronous commit work.
    public Submission? BeginSubmission(string submissionId)
    {
        lock (_gate)
        {
            long? sound = SoundIsAvailable() ? _soundRevision : null;
            long? music = MusicIsAvailable() ? _musicRevision : null;
            _pending = sound.HasValue || music.HasValue
                ? new Submission(submissionId, _driver?.InterruptionRevision ?? 0, sound, music)
                : null;
            return _pending;
        }
    }

    public void PlayCommitted(Submission? submission, CyberDefenseConsumptionResult? result)
    {
        lock (_gate)
        {
            if (submission is null || !ReferenceEquals(_pending, submission)) return;
            _pending = null;
            if (result?.SubmissionId != submission.Id || !IsForeground || SelectCue(result) is not { } cue) return;

            if (cue == CyberDefenseSoundCue.BossDefeat && submission.MusicRevision == _musicRevision && MusicIsAvailable())
            {
                try { _driver?.PlayVictory(submission.InterruptionRevision); }
                catch { /* Playback is independent of the committed result. */ }
            }

            if (submission.SoundRevision != _soundRevision || !SoundIsAvailable()) return;
            StopPlayback();
            try
            {
                if (_driver?.Start(cue, submission.InterruptionRevision) is not { } playback) return;
                _playback = playback;
                // Expire the replaceable cue even if native startup stalls or no samples are consumed.
                _expiry = _clock.CreateTimer(_ => Expire(playback), null, TimeSpan.FromMilliseconds(750),
                    Timeout.InfiniteTimeSpan);
            }
            catch
            {
                StopPlayback();
            }
        }
    }

    private static CyberDefenseSoundCue? SelectCue(CyberDefenseConsumptionResult? result)
    {
        if (result is not { Status: CyberDefenseConsumptionStatus.Success,
                Receipt: { ReceiptKind: CyberDefenseReceiptKind.Applied, TransitionResult: { } transition } receipt })
        {
            return null;
        }

        if (transition.IsSectorCompleted) return CyberDefenseSoundCue.BossDefeat;
        if (transition.IsOpponentDefeated) return CyberDefenseSoundCue.EnemyDefeat;
        if (transition.AbsorbedEnemyDamage > 0)
        {
            return transition.AppliedPlayerDamage > 0 ? CyberDefenseSoundCue.ShieldAndDamage : CyberDefenseSoundCue.Shield;
        }

        if (!transition.IsCorrect) return CyberDefenseSoundCue.Damage;
        if (transition.AppliedOpponentDamage <= 0) return null;
        return receipt.CriticalBonusPercent is > 0 ? CyberDefenseSoundCue.CriticalHit : CyberDefenseSoundCue.Hit;
    }

    public void Stop()
    {
        lock (_gate)
        {
            _pending = null;
            _scene = null;
            ApplyMusic(null);
            StopPlayback();
        }
    }

    public void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (!enabled)
            {
                _soundRevision++;
                StopPlayback();
            }
            _preferences.SetSoundEffectsEnabled(enabled);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _session.AppForegroundStateChanged -= OnForegroundChanged;
            Stop();
        }
    }

    private bool IsForeground => !_disposed && _session.IsAppForeground;

    private bool SoundIsAvailable()
    {
        if (!IsForeground) return false;
        try { return IsEnabled; }
        catch { return false; }
    }

    private bool MusicIsAvailable()
    {
        if (!IsForeground || !_scene.HasValue) return false;
        try { return IsMusicEnabled; }
        catch { return false; }
    }

    private void ApplyMusic(CyberDefenseMusicScene? scene)
    {
        try { _driver?.SetMusic(scene); }
        catch { /* Optional audio cannot affect play or navigation. */ }
    }

    private void OnForegroundChanged(object? sender, EventArgs e)
    {
        if (!_session.IsAppForeground) Stop();
    }

    private void Expire(IDisposable playback)
    {
        lock (_gate)
        {
            if (ReferenceEquals(_playback, playback)) StopPlayback();
        }
    }

    private void StopPlayback()
    {
        _expiry?.Dispose();
        _expiry = null;
        var playback = _playback;
        _playback = null;
        try { playback?.Dispose(); }
        catch { /* Playback shutdown cannot affect play or navigation. */ }
    }
}
