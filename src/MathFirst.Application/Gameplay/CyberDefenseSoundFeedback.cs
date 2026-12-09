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
    // The returned lease owns one playback and stops it on disposal.
    IDisposable? Start(CyberDefenseSoundCue cue);
}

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
        internal Submission(string id) => Id = id;
        internal string Id { get; }
    }

    public bool IsEnabled => _preferences.GetSoundEffectsEnabled();

    // Call at accepted user input, before any asynchronous commit work.
    public Submission? BeginSubmission(string submissionId)
    {
        lock (_gate)
        {
            _pending = CanPlay() ? new Submission(submissionId) : null;
            return _pending;
        }
    }

    public void PlayCommitted(Submission? submission, CyberDefenseConsumptionResult? result)
    {
        lock (_gate)
        {
            if (submission is null || !ReferenceEquals(_pending, submission)) return;
            _pending = null;
            if (result?.SubmissionId != submission.Id || !CanPlay() || SelectCue(result) is not { } cue) return;

            StopPlayback();
            try
            {
                if (_driver?.Start(cue) is not { } playback) return;
                _playback = playback;
                // Native completion normally closes the lease sooner. The deadline covers a missing callback.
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
            StopPlayback();
        }
    }

    public void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (!enabled) Stop();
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

    private bool CanPlay()
    {
        if (_disposed || !_session.IsAppForeground) return false;
        try { return IsEnabled; }
        catch { return false; }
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
