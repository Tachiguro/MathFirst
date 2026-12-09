namespace MathFirst.Application.Gameplay;

/// <summary>Original, mono 16-bit PCM effects shared by the two native renderers.</summary>
public static class CyberDefenseSoundClip
{
    public const int SampleRate = 24_000;

    public static short[] Synthesize(CyberDefenseSoundCue cue)
    {
        Tone[] tones = cue switch
        {
            CyberDefenseSoundCue.Hit => [new(0, 94, 900, 320, .23, .42), new(0, 38, 1_760, 920, .09, .05)],
            CyberDefenseSoundCue.CriticalHit => [new(0, 138, 560, 225, .27, .33), new(8, 118, 1_530, 540, .12, .21),
                new(38, 105, 1_160, 1_820, .10, .05)],
            CyberDefenseSoundCue.Damage => [Damage(0)],
            CyberDefenseSoundCue.Shield => [Shield(0)],
            CyberDefenseSoundCue.ShieldAndDamage => [Shield(0), Damage(108)],
            CyberDefenseSoundCue.EnemyDefeat => [new(0, 105, 690, 350, .21, .35), new(47, 105, 1_750, 1_020, .11, .33),
                new(100, 122, 1_230, 550, .12, .56)],
            CyberDefenseSoundCue.BossDefeat => [new(0, 217, 720, 180, .28, .36), new(26, 150, 1_100, 420, .13, .22),
                new(108, 168, 1_530, 780, .14, .44), new(162, 158, 920, 420, .09, .49)],
            _ => throw new ArgumentOutOfRangeException(nameof(cue))
        };

        var mix = new double[tones.Max(tone => Frames(tone.DelayMs + tone.DurationMs))];
        var noise = new Random(144);
        foreach (var tone in tones)
        {
            int offset = Frames(tone.DelayMs);
            int count = Frames(tone.DurationMs);
            double phase = 0;
            double filteredNoise = 0;
            for (int frame = 0; frame < count; frame++)
            {
                double progress = frame / (double)(count - 1);
                double frequency = tone.StartHz + (tone.EndHz - tone.StartHz) * progress;
                phase += Math.Tau * frequency / SampleRate;
                filteredNoise += .34 * (2 * noise.NextDouble() - 1 - filteredNoise);
                double envelope = Math.Min(1, frame / (double)Frames(5)) * (1 - progress) * (1 - progress);
                double signal = (1 - tone.Noise) * (.8 * Math.Sin(phase) + .2 * Math.Sin(phase * 2)) +
                    tone.Noise * filteredNoise;
                mix[offset + frame] += tone.Gain * envelope * signal;
            }
        }

        return Array.ConvertAll(mix, sample => (short)Math.Round(short.MaxValue * Math.Clamp(sample, -.38, .38)));
    }

    private static int Frames(int milliseconds) => milliseconds * SampleRate / 1_000;
    private static Tone Shield(int delay) => new(delay, 128, 470, 1_420, .23, .06);
    private static Tone Damage(int delay) => new(delay, 138, 410, 185, .19, .21);

    private readonly record struct Tone(int DelayMs, int DurationMs, double StartHz, double EndHz,
        double Gain, double Noise);
}
