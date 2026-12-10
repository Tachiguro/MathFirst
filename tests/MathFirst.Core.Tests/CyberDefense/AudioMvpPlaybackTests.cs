namespace MathFirst.Core.Tests.CyberDefense;

using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Channels;
using MathFirst.Application.Gameplay;

public sealed class AudioMvpPlaybackTests
{
    [Fact]
    public async Task MusicIsReproducibleAndEvolvesAcrossFixedSizeWindows()
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        using var referenceOutput = new ControlledOutput();
        using var referenceDriver = new CyberDefenseAudioDriver(referenceOutput);
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        referenceDriver.SetMusic(CyberDefenseMusicScene.Normal);
        var playback = (await output.NextAsync()).Playback;
        var reference = (await referenceOutput.NextAsync()).Playback;
        short[] frames = new short[CyberDefensePcmPlayback.BlockFrames];
        short[] expected = new short[frames.Length];
        var windows = new HashSet<string>();
        using var signature = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int peak = 0;
        int previous = 0;
        for (int window = 0; window < 32; window++)
        {
            for (int block = 0; block < 200; block++)
            {
                Assert.True(playback.TryRender(frames, frames.Length, playback.QueueRevision));
                Assert.True(reference.TryRender(expected, expected.Length, reference.QueueRevision));
                Assert.True(frames.AsSpan().SequenceEqual(expected));
                signature.AppendData(MemoryMarshal.AsBytes(frames.AsSpan()));
                foreach (short frame in frames)
                {
                    if (Math.Abs(frame - previous) > 2_500)
                        Assert.Fail("Music must join consecutive blocks without discontinuities.");
                    previous = frame;
                    peak = Math.Max(peak, Math.Abs((int)frame));
                }
            }
            Assert.True(windows.Add(Convert.ToHexString(signature.GetHashAndReset())), "A full musical window was repeated.");
        }

        Assert.InRange(peak, 400, 5_900);
        Assert.Equal(1, output.Starts);
    }

    [Fact]
    public async Task BossAndVictoryChangeTheMixAndThenReturnToNormal()
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        using var referenceOutput = new ControlledOutput();
        using var referenceDriver = new CyberDefenseAudioDriver(referenceOutput);
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        referenceDriver.SetMusic(CyberDefenseMusicScene.Normal);
        var playback = (await output.NextAsync()).Playback;
        var reference = (await referenceOutput.NextAsync()).Playback;
        Assert.Equal(Render(reference), Render(playback));

        driver.SetMusic(CyberDefenseMusicScene.Boss);
        for (int i = 0; i < 10; i++) { Render(reference); Render(playback); }
        Assert.False(Render(reference).SequenceEqual(Render(playback)));

        driver.SetMusic(CyberDefenseMusicScene.Normal);
        driver.PlayVictory(driver.InterruptionRevision);
        Assert.False(Render(reference).SequenceEqual(Render(playback)));
        for (int i = 0; i < 40; i++) { Render(reference); Render(playback); }
        Assert.Equal(Render(reference), Render(playback));
        Assert.Equal(1, output.Starts);
    }

    [Fact]
    public async Task MusicAndCuesShareAnOutputAndCancelIndependently()
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        var playback = (await output.NextAsync()).Playback;
        var quiet = Render(playback);
        Assert.Contains(quiet, sample => sample != 0);

        using var cue = driver.Start(CyberDefenseSoundCue.Hit);
        var mixed = Render(playback);
        Assert.InRange(mixed.Max(sample => Math.Abs((int)sample)), 3_000, 24_000);
        Assert.Equal(1, output.Starts);

        var beforeCueOff = playback.QueueRevision;
        cue!.Dispose();
        Assert.False(playback.TryRender(new short[480], 480, beforeCueOff));
        Assert.Contains(Render(playback), sample => sample != 0);

        using var otherCue = driver.Start(CyberDefenseSoundCue.Damage);
        var beforeMusicOff = playback.QueueRevision;
        driver.SetMusic(null);
        Assert.False(playback.TryRender(new short[480], 480, beforeMusicOff));
        Assert.Equal(CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.Damage)[..480], Render(playback));
        Assert.False(playback.IsClosed);
        otherCue!.Dispose();
        Assert.True(playback.IsClosed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CoalescedMusicOffOnCancelsActiveOrPendingVictoryAndPreservesTheCue(bool renderVictory)
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        using var referenceOutput = new ControlledOutput();
        using var referenceDriver = new CyberDefenseAudioDriver(referenceOutput);
        driver.SetMusic(CyberDefenseMusicScene.Boss);
        referenceDriver.SetMusic(CyberDefenseMusicScene.Boss);
        var playback = (await output.NextAsync()).Playback;
        var reference = (await referenceOutput.NextAsync()).Playback;
        for (int i = 0; i < 10; i++) Assert.Equal(Render(reference), Render(playback));

        using var cue = driver.Start(CyberDefenseSoundCue.BossDefeat);
        using var referenceCue = referenceDriver.Start(CyberDefenseSoundCue.BossDefeat);
        long oldQueue = playback.QueueRevision;
        long revision = driver.InterruptionRevision;
        driver.PlayVictory(revision);
        if (renderVictory)
            Assert.False(Render(reference).SequenceEqual(Render(playback)));

        driver.SetMusic(null);
        driver.SetMusic(CyberDefenseMusicScene.Boss);

        // The reference observes Off without advancing the cue or music sample clock.
        referenceDriver.SetMusic(null);
        Render(reference, 0);
        referenceDriver.SetMusic(CyberDefenseMusicScene.Boss);
        var pendingBuffer = new short[CyberDefensePcmPlayback.BlockFrames];
        Array.Fill(pendingBuffer, short.MinValue);
        Assert.False(playback.TryRender(pendingBuffer, pendingBuffer.Length, oldQueue));
        Assert.All(pendingBuffer, sample => Assert.Equal(short.MinValue, sample));

        short[] actual = Render(playback);
        Assert.Equal(Render(reference), actual);
        short[] effect = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.BossDefeat);
        int cueOffset = renderVictory ? actual.Length : 0;
        Assert.Equal(effect[cueOffset..(cueOffset + 32)], actual[..32]);
        Assert.InRange(actual.Max(sample => Math.Abs((int)sample)), 1, 24_000);
        Assert.Equal(1, output.Starts);

        driver.PlayVictory(revision);
        short[] freshVictory = Render(playback);
        Assert.False(Render(reference).SequenceEqual(freshVictory));
        Assert.InRange(freshVictory.Max(sample => Math.Abs((int)sample)), 1, 24_000);
    }

    [Fact]
    public async Task StableNativeMusicModeSerializesBothFocusTransitionsWithoutAudioReplay()
    {
        using var output = new ControlledOutput(requiresStableMusicMode: true);
        using var driver = new CyberDefenseAudioDriver(output);
        using var referenceOutput = new ControlledOutput();
        using var referenceDriver = new CyberDefenseAudioDriver(referenceOutput);
        using var cue = driver.Start(CyberDefenseSoundCue.BossDefeat);
        using var referenceCue = referenceDriver.Start(CyberDefenseSoundCue.BossDefeat);
        short[] effect = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.BossDefeat);
        var owner = await output.NextAsync();
        var reference = (await referenceOutput.NextAsync()).Playback;
        Assert.False(owner.MusicMode);
        Assert.Equal(Render(reference), Render(owner.Playback));
        long revision = driver.InterruptionRevision;
        int cueOffset = CyberDefensePcmPlayback.BlockFrames;

        for (int i = 0; i < 4; i++)
        {
            driver.SetMusic(CyberDefenseMusicScene.Normal);
            referenceDriver.SetMusic(CyberDefenseMusicScene.Normal);
            Assert.True(owner.Playback.IsClosed);
            Assert.Equal(2 * i + 1, output.Starts);
            var retiredCueOwner = owner;
            retiredCueOwner.Release();
            var musicOwner = await output.NextAsync();
            Assert.True(musicOwner.MusicMode);
            retiredCueOwner.Playback.Interrupt();
            Assert.False(musicOwner.Playback.IsClosed);
            Assert.Equal(revision, driver.InterruptionRevision);
            Assert.Equal(Render(reference), Render(musicOwner.Playback));
            cueOffset += CyberDefensePcmPlayback.BlockFrames;

            driver.SetMusic(CyberDefenseMusicScene.Boss);
            referenceDriver.SetMusic(CyberDefenseMusicScene.Boss);
            Assert.False(musicOwner.Playback.IsClosed);
            Assert.Equal(2 * i + 2, output.Starts);
            driver.PlayVictory(revision);
            Assert.False(Render(reference).SequenceEqual(Render(musicOwner.Playback)));
            cueOffset += CyberDefensePcmPlayback.BlockFrames;

            driver.SetMusic(null);
            referenceDriver.SetMusic(null);
            Assert.True(musicOwner.Playback.IsClosed);
            Assert.Equal(2 * i + 2, output.Starts);
            musicOwner.Release();
            owner = await output.NextAsync();
            Assert.False(owner.MusicMode);
            musicOwner.Playback.Interrupt();
            Assert.False(owner.Playback.IsClosed);
            Assert.Equal(revision, driver.InterruptionRevision);
            short[] effectOnly = Render(owner.Playback);
            Assert.Equal(Render(reference), effectOnly);
            Assert.Equal(effect[cueOffset..(cueOffset + effectOnly.Length)], effectOnly);
            cueOffset += effectOnly.Length;
        }

        Assert.Equal(9, output.Starts);
        Assert.Equal(1, output.MaximumActive);
        owner.Release();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task StableNativeMusicModeFailsClosedIfReplacementFocusIsDeniedOrLost(bool initiallyMusic,
        bool focusLost)
    {
        using var output = new ControlledOutput(requiresStableMusicMode: true);
        using var driver = new CyberDefenseAudioDriver(output);
        if (initiallyMusic) driver.SetMusic(CyberDefenseMusicScene.Boss);
        using var cue = driver.Start(CyberDefenseSoundCue.BossDefeat);
        var first = await output.NextAsync();
        Assert.Equal(initiallyMusic, first.MusicMode);
        long revision = driver.InterruptionRevision;
        if (initiallyMusic) driver.PlayVictory(revision);
        Render(first.Playback);

        driver.SetMusic(initiallyMusic ? null : CyberDefenseMusicScene.Boss);
        Assert.True(first.Playback.IsClosed);
        first.Release();
        var replacement = await output.NextAsync();
        Assert.NotEqual(initiallyMusic, replacement.MusicMode);
        if (focusLost) replacement.Playback.Interrupt();
        replacement.Release(); // A denied focus request returns without rendering.
        Assert.True(SpinWait.SpinUntil(() => replacement.Playback.IsClosed, TimeSpan.FromSeconds(10)));
        Assert.NotEqual(revision, driver.InterruptionRevision);
        Assert.Null(driver.Start(CyberDefenseSoundCue.BossDefeat, revision));
        driver.PlayVictory(revision);
        Assert.Equal(2, output.Starts);

        using var freshCue = driver.Start(CyberDefenseSoundCue.Damage);
        var fresh = await output.NextAsync();
        Assert.False(fresh.MusicMode);
        first.Playback.Interrupt();
        replacement.Playback.Interrupt();
        Assert.Equal(CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.Damage)[..CyberDefensePcmPlayback.BlockFrames],
            Render(fresh.Playback));
        Assert.Equal(1, output.MaximumActive);
        fresh.Release();
    }

    [Fact]
    public async Task StableNativeMusicModeCancelsThePendingHandoffIfTheRetiringOwnerLosesFocus()
    {
        using var output = new ControlledOutput(requiresStableMusicMode: true);
        using var driver = new CyberDefenseAudioDriver(output);
        using var cue = driver.Start(CyberDefenseSoundCue.BossDefeat);
        var owner = await output.NextAsync();
        long revision = driver.InterruptionRevision;
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        driver.SetMusic(null);
        driver.SetMusic(CyberDefenseMusicScene.Boss);
        Assert.True(owner.Playback.IsClosed);
        Assert.Equal(1, output.Starts);

        owner.Playback.Interrupt();
        Assert.NotEqual(revision, driver.InterruptionRevision);
        using var freshCue = driver.Start(CyberDefenseSoundCue.Damage);
        owner.Release();
        var fresh = await output.NextAsync();
        Assert.False(fresh.MusicMode);
        owner.Playback.Interrupt();
        Assert.Equal(CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.Damage)[..CyberDefensePcmPlayback.BlockFrames],
            Render(fresh.Playback));
        Assert.Equal(2, output.Starts);
        Assert.Equal(1, output.MaximumActive);
        fresh.Release();
    }

    [Fact]
    public async Task PlayingAFullVolumeCueDucksOnlyTheMusicContribution()
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        using var referenceOutput = new ControlledOutput();
        using var referenceDriver = new CyberDefenseAudioDriver(referenceOutput);
        driver.SetMusic(CyberDefenseMusicScene.Boss);
        referenceDriver.SetMusic(CyberDefenseMusicScene.Boss);
        var playback = (await output.NextAsync()).Playback;
        var reference = (await referenceOutput.NextAsync()).Playback;
        for (int i = 0; i < 10; i++)
        {
            Render(playback);
            Render(reference);
        }

        using var cue = driver.Start(CyberDefenseSoundCue.BossDefeat);
        short[] effect = CyberDefenseSoundClip.Synthesize(CyberDefenseSoundCue.BossDefeat);
        Render(playback);
        Render(reference);
        short[] combined = Render(playback);
        short[] unducked = Render(reference);
        Assert.Contains(unducked, sample => Math.Abs((int)sample) > 400);
        for (int i = 0; i < combined.Length; i++)
        {
            Assert.InRange(Math.Abs(combined[i] - effect[i + combined.Length] - .45 * unducked[i]), 0, 1);
        }
    }

    [Fact]
    public async Task InterruptDropsStaleRequestsAndASecondOutputWaitsForTeardown()
    {
        using var output = new ControlledOutput();
        using var driver = new CyberDefenseAudioDriver(output);
        driver.SetMusic(CyberDefenseMusicScene.Boss);
        var first = await output.NextAsync();
        var revision = driver.InterruptionRevision;
        first.Playback.Interrupt();
        Assert.True(first.Playback.IsClosed);
        Assert.NotEqual(revision, driver.InterruptionRevision);
        Assert.Null(driver.Start(CyberDefenseSoundCue.BossDefeat, revision));
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        Assert.Equal(1, output.Starts);

        driver.SetMusic(null);
        driver.SetMusic(CyberDefenseMusicScene.Normal);
        Assert.Equal(1, output.Starts);
        first.Release();
        var second = await output.NextAsync();
        first.Playback.Interrupt();
        Assert.False(second.Playback.IsClosed);
        Assert.Equal(2, output.Starts);
        driver.Dispose();
        driver.Dispose();
        Assert.True(second.Playback.IsClosed);
        Assert.Null(driver.Start(CyberDefenseSoundCue.Hit));
        second.Release();
    }

    private static short[] Render(CyberDefensePcmPlayback playback, int frames = CyberDefensePcmPlayback.BlockFrames)
    {
        short[] buffer = new short[frames];
        Assert.True(playback.TryRender(buffer, buffer.Length, playback.QueueRevision));
        return buffer;
    }

    private sealed class ControlledOutput(bool requiresStableMusicMode = false) : ICyberDefensePcmOutput, IDisposable
    {
        private readonly Channel<RunningPlayback> _starts = Channel.CreateUnbounded<RunningPlayback>();
        private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _count;
        private int _active;
        private int _maximumActive;

        public bool RequiresStableMusicMode { get; } = requiresStableMusicMode;
        public int Starts => Volatile.Read(ref _count);
        public int MaximumActive => Volatile.Read(ref _maximumActive);

        public void Play(CyberDefensePcmPlayback playback)
        {
            Interlocked.Increment(ref _count);
            int active = Interlocked.Increment(ref _active);
            Volatile.Write(ref _maximumActive, Math.Max(MaximumActive, active));
            var started = new RunningPlayback(playback);
            _starts.Writer.TryWrite(started);
            try { Task.WhenAny(started.Released, _disposed.Task).GetAwaiter().GetResult(); }
            finally { Interlocked.Decrement(ref _active); }
        }

        public async Task<RunningPlayback> NextAsync() =>
            await _starts.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        public void Dispose() => _disposed.TrySetResult();
    }

    private sealed class RunningPlayback(CyberDefensePcmPlayback playback)
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CyberDefensePcmPlayback Playback { get; } = playback;
        public bool MusicMode { get; } = playback.HasMusic;
        public Task Released => _released.Task;
        public void Release() => _released.TrySetResult();
    }
}
