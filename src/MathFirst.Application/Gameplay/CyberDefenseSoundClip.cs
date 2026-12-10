namespace MathFirst.Application.Gameplay;

/// <summary>Original, mono 16-bit PCM effects shared by the two native renderers.</summary>
public static class CyberDefenseSoundClip
{
    public const int SampleRate = 24_000;

    public static short[] Synthesize(CyberDefenseSoundCue cue)
    {
        if (cue == CyberDefenseSoundCue.ShieldAndDamage)
        {
            short[] shield = Synthesize(CyberDefenseSoundCue.Shield);
            short[] damage = Synthesize(CyberDefenseSoundCue.Damage);
            var combined = new short[shield.Length + Frames(6) + damage.Length];
            shield.CopyTo(combined, 0);
            damage.CopyTo(combined, combined.Length - damage.Length);
            return combined;
        }

        Tone[] tones = cue switch
        {
            // A dry impact followed by the short metallic body of the emitter.
            CyberDefenseSoundCue.Hit => [new(0, 31, 2_280, 770, .19, .62, 1, .32),
                new(2, 94, 355, 168, .23, .12, 4, .45)],
            CyberDefenseSoundCue.CriticalHit => [new(0, 52, 2_750, 1_120, .25, .48, 1, .42),
                new(2, 131, 410, 110, .20, .09, 5, .61), new(34, 113, 1_120, 1_670, .12, .12, 8, .26)],
            // Falling low interference for damage, rising paired resonances for an absorption.
            CyberDefenseSoundCue.Damage => [new(0, 164, 220, 76, .28, .13, 5, .82),
                new(11, 89, 685, 230, .17, .72, 4, .55)],
            CyberDefenseSoundCue.Shield => [new(0, 143, 375, 860, .24, .12, 9, .18),
                new(5, 147, 562, 1_290, .15, .16, 11, .22), new(33, 54, 2_190, 1_450, .08, .68, 3, .40)],
            CyberDefenseSoundCue.EnemyDefeat => [new(0, 110, 885, 190, .23, .40, 4, .67),
                new(54, 95, 1_410, 660, .15, .59, 3, .38), new(117, 90, 730, 275, .13, .46, 3, .46)],
            CyberDefenseSoundCue.BossDefeat => [new(0, 220, 315, 68, .25, .21, 6, .77),
                new(22, 126, 1_680, 440, .20, .66, 3, .49), new(126, 178, 440, 441, .16, .08, 12, .12),
                new(191, 210, 659, 660, .14, .07, 15, .11)],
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
                double frequency = tone.EndHz + (tone.StartHz - tone.EndHz) * (1 - progress) * (1 - progress);
                phase += Math.Tau * frequency / SampleRate;
                double whiteNoise = 2 * noise.NextDouble() - 1;
                filteredNoise += (.14 + .48 * (1 - progress)) * (whiteNoise - filteredNoise);
                double attack = Math.Min(1, frame / (double)Frames(tone.AttackMs));
                double envelope = attack * attack * (3 - 2 * attack) * (1 - progress) * (1 - progress);
                double modulation = tone.Modulation * (1 - progress) * Math.Sin(phase * 1.49);
                double signal = (1 - tone.Noise) * (.82 * Math.Sin(phase + modulation) + .18 * Math.Sin(phase * 2)) +
                    tone.Noise * filteredNoise;
                mix[offset + frame] += tone.Gain * envelope * signal;
            }
        }

        return Array.ConvertAll(mix, sample => (short)Math.Round(short.MaxValue * Math.Clamp(sample, -.38, .38)));
    }

    private static int Frames(int milliseconds) => milliseconds * SampleRate / 1_000;
    private readonly record struct Tone(int DelayMs, int DurationMs, double StartHz, double EndHz,
        double Gain, double Noise, int AttackMs, double Modulation);
}
