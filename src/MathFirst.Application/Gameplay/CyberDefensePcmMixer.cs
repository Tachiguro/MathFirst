namespace MathFirst.Application.Gameplay;

internal sealed class CyberDefensePcmMixer
{
    private readonly CyberDefenseProceduralMusic _music = new();
    private CyberDefenseAudioDriver.CueLease? _cue;
    private short[]? _clip;
    private int _clipFrame;
    private int _tailFrames;
    private long _victory;
    private long _musicRevision;
    private double _duck;

    public void Render(Span<short> samples, CyberDefenseAudioDriver.MixPlan plan)
    {
        if (!ReferenceEquals(_cue, plan.Cue))
        {
            _cue = plan.Cue;
            _clip = _cue is null ? null : Clips.ByCue[(int)_cue.Cue];
            _clipFrame = 0;
            _tailFrames = 0;
        }

        if (_musicRevision != plan.MusicRevision)
        {
            _musicRevision = plan.MusicRevision;
            _music.Suspend();
            _duck = 0;
        }
        if (_victory != plan.Victory)
        {
            _victory = plan.Victory;
            if (_victory != 0) _music.BeginVictory();
        }

        for (int i = 0; i < samples.Length; i++)
        {
            bool cueActive = _clip is not null && _clipFrame < _clip.Length;
            int effect = cueActive ? _clip![_clipFrame++] : 0;
            if (plan.Music is not { } scene)
            {
                samples[i] = (short)effect;
                _duck = 0;
                continue;
            }

            _duck = cueActive ? Math.Min(1, _duck + 1d / 360) : Math.Max(0, _duck - 1d / 1_920);
            double music = _music.NextSample(scene) * (1 - .55 * _duck);
            samples[i] = (short)Math.Round(effect + short.MaxValue * music);
        }

        if (_clip is not null && _clipFrame >= _clip.Length && !_cue!.IsDrained)
        {
            _tailFrames += samples.Length;
            // Count an extra block because the cue can end anywhere in its final block.
            if (_tailFrames >= CyberDefensePcmPlayback.MaximumNativeFrames + CyberDefensePcmPlayback.BlockFrames)
                _cue.MarkDrained();
        }
    }

    private static class Clips
    {
        internal static readonly short[][] ByCue =
            Enum.GetValues<CyberDefenseSoundCue>().Select(CyberDefenseSoundClip.Synthesize).ToArray();
    }
}
