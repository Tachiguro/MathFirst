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

    private static short[] Render(CyberDefensePcmPlayback playback)
    {
        short[] buffer = new short[CyberDefensePcmPlayback.BlockFrames];
        Assert.True(playback.TryRender(buffer, buffer.Length, playback.QueueRevision));
        return buffer;
    }

    private sealed class ControlledOutput : ICyberDefensePcmOutput, IDisposable
    {
        private readonly Channel<RunningPlayback> _starts = Channel.CreateUnbounded<RunningPlayback>();
        private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _count;

        public int Starts => Volatile.Read(ref _count);

        public void Play(CyberDefensePcmPlayback playback)
        {
            Interlocked.Increment(ref _count);
            var started = new RunningPlayback(playback);
            _starts.Writer.TryWrite(started);
            Task.WhenAny(started.Released, _disposed.Task).GetAwaiter().GetResult();
        }

        public async Task<RunningPlayback> NextAsync() =>
            await _starts.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        public void Dispose() => _disposed.TrySetResult();
    }

    private sealed class RunningPlayback(CyberDefensePcmPlayback playback)
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CyberDefensePcmPlayback Playback { get; } = playback;
        public Task Released => _released.Task;
        public void Release() => _released.TrySetResult();
    }
}
