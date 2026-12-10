namespace MathFirst.Application.Gameplay;

/// <summary>Sample-clock synthesis with a single four-second window and no event history.</summary>
internal sealed class CyberDefenseProceduralMusic
{
    private const int SampleRate = CyberDefenseSoundClip.SampleRate;
    private const int StepFrames = SampleRate / 2;
    internal const int WindowFrames = 8 * StepFrames;
    internal const int VictoryFrames = 3 * (SampleRate / 5);
    private const int TransitionFrames = SampleRate / 5;
    private const int PadFadeFrames = SampleRate / 3;
    private const ulong SoundtrackSeed = 0xD4C0_A5F7_138B_194E;
    private static readonly int[] Roots = [45, 41, 48, 43, 45, 41, 43, 45];
    private static readonly double[] VictoryNotes = [440, 523.251, 659.255];

    private ulong _windowIndex;
    private int _frame;
    private Window _window = Compose(0);
    private int _intensity;
    private int _entryGain;
    private int _victoryFrame = VictoryFrames;

    public void BeginVictory() => _victoryFrame = 0;

    public void Suspend()
    {
        _entryGain = 0;
        _victoryFrame = VictoryFrames;
    }

    public double NextSample(CyberDefenseMusicScene scene)
    {
        _entryGain = Math.Min(TransitionFrames, _entryGain + 1);
        _intensity = scene == CyberDefenseMusicScene.Boss
            ? Math.Min(TransitionFrames, _intensity + 1)
            : Math.Max(0, _intensity - 1);
        double tension = _intensity / (double)TransitionFrames;
        int step = _frame / StepFrames;
        int stepFrame = _frame % StepFrames;

        // A two-oscillator pad, a sparse arpeggio and a low pulse share the same harmony.
        double padEnvelope = SmoothEdge(_frame, WindowFrames, PadFadeFrames);
        double padMotion = .86 + .14 * Sine(_frame, _window.DriftHz);
        double pad = .075 * padEnvelope * padMotion *
            (.68 * Sine(_frame, _window.Root) + .32 * Sine(_frame, _window.Fifth));

        double pluck = 0;
        if (stepFrame < _window.PluckFrames && (_window.PluckSteps & (1 << step)) != 0)
        {
            double note = (step % 4) switch
            {
                0 => _window.Octave,
                1 => _window.Third,
                2 => _window.UpperFifth,
                _ => _window.UpperOctave
            };
            double envelope = SmoothEdge(stepFrame, _window.PluckFrames, 600, 3_900);
            pluck = (.025 + .013 * tension) * envelope * Sine(stepFrame, note);
        }

        double pulse = 0;
        if (stepFrame < 7_200)
        {
            double accent = (step & 1) == 0 ? 1 : .15 + .85 * tension;
            pulse = (.018 + .032 * tension) * accent * SmoothEdge(stepFrame, 7_200, 1_000, 4_800)
                * Sine(stepFrame, _window.Root * .5);
        }

        double next = (pad + pluck + pulse) * SmoothStep(_entryGain / (double)TransitionFrames);
        if (_victoryFrame < VictoryFrames)
        {
            const int noteFrames = VictoryFrames / 3;
            int position = _victoryFrame % noteFrames;
            double envelope = SmoothEdge(position, noteFrames, 440, 2_500);
            double note = Sine(position, VictoryNotes[_victoryFrame / noteFrames]);
            next = next * (1 - .38 * envelope) + .067 * envelope * note;
            _victoryFrame++;
        }

        if (++_frame == WindowFrames)
        {
            _frame = 0;
            _window = Compose(++_windowIndex);
        }
        return next;
    }

    private static Window Compose(ulong windowIndex)
    {
        // A stable harmonic phrase recurs. The window index changes the internal rhythm and timbre.
        ulong variation = MixBits(unchecked(SoundtrackSeed + windowIndex * 0x9E37_79B9_7F4A_7C15));
        int root = Roots[(int)(windowIndex % (ulong)Roots.Length)];
        int third = root == 45 ? 3 : 4;
        int pluckSteps = 1 | (1 << (2 + (int)(variation & 1))) | (1 << (5 + (int)((variation >> 1) & 1)));
        int pluckFrames = 5_760 + (int)((variation >> 2) & 0x7FF);
        double driftHz = .26 + ((variation >> 13) & 0xFFFF) * (.44 / 65_535);
        return new Window(Hertz(root), Hertz(root + 7), Hertz(root + 12), Hertz(root + 12 + third),
            Hertz(root + 19), Hertz(root + 24), driftHz, pluckSteps, pluckFrames);
    }

    private static ulong MixBits(ulong x)
    {
        unchecked
        {
            x = (x ^ (x >> 30)) * 0xBF58_476D_1CE4_E5B9;
            x = (x ^ (x >> 27)) * 0x94D0_49BB_1331_11EB;
            return x ^ (x >> 31);
        }
    }

    private static double Hertz(int midiNote) => 440 * Math.Pow(2, (midiNote - 69) / 12d);
    private static double Sine(int frame, double hz) => Math.Sin(Math.Tau * frame * hz / SampleRate);
    private static double SmoothEdge(int frame, int frames, int fade) => SmoothEdge(frame, frames, fade, fade);
    private static double SmoothEdge(int frame, int frames, int attack, int release) =>
        SmoothStep(Math.Min(1, Math.Min(frame / (double)attack, (frames - 1 - frame) / (double)release)));
    private static double SmoothStep(double x) => x * x * (3 - 2 * x);

    private readonly record struct Window(double Root, double Fifth, double Octave, double Third,
        double UpperFifth, double UpperOctave, double DriftHz, int PluckSteps, int PluckFrames);
}
