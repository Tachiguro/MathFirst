namespace MathFirst.Core.Tests.CyberDefense;

using MathFirst.Application.Gameplay;

public sealed class AudioMvpSoundClipTests
{
    [Fact]
    public void CompositeContainsBothCompleteDistinctCuesInOrder()
    {
        short[] shield = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.Shield);
        short[] damage = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.Damage);
        short[] composite = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.ShieldAndDamage);

        Assert.True(composite.Length >= shield.Length + damage.Length);
        Assert.Equal(shield, composite[..shield.Length]);
        Assert.Equal(damage, composite[^damage.Length..]);
        Assert.InRange(composite.Length - shield.Length - damage.Length, 0, 240);
    }

    [Fact]
    public void EveryCueHasADeterministicBoundedDistinctPcmSignature()
    {
        Assert.Equal(24_000, CyberDefenseSoundClip.SampleRate);
        var signatures = new HashSet<string>();
        foreach (var cue in Enum.GetValues<CyberDefenseSoundCue>())
        {
            short[] samples = CyberDefenseSoundClip.Synthesize(cue);
            Assert.Equal(samples, CyberDefenseSoundClip.Synthesize(cue));
            Assert.InRange(samples.Length, 1_200, 12_000);
            Assert.Equal(0, samples[0]);
            Assert.Equal(0, samples[^1]);
            Assert.InRange(samples.Max(sample => Math.Abs((int)sample)), 1_500, 18_022);
            Assert.True(signatures.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Runtime.InteropServices.MemoryMarshal.AsBytes(samples.AsSpan())))));
        }
    }
}
