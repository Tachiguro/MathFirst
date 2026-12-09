namespace MathFirst.Core.Tests.CyberDefense;

using System.Text;
using System.Text.RegularExpressions;
using MathFirst.Application.Gameplay;
using MathFirst.Application.Persistence;
using MathFirst.Domain.CyberDefense;
using MathFirst.Infrastructure.Sqlite.Gameplay;
using MenuFixture = Issue125GameMenuTests.MenuFixture;
using MenuOptions = Issue125GameMenuTests.MenuOptions;

public sealed class Issue143CombatEffectTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly Issue125GameMenuTests _suite = new();

    [Fact]
    public async Task SoundPlaysOnlyAfterAFreshCommitAndDoesNotReplayOnRemount()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver));
        Assert.Empty(driver.Cues);
        await f.StartAsync();
        Assert.Empty(driver.Cues);

        await f.SubmitAsync(correct: true);
        Assert.Equal([CyberDefenseSoundCue.Hit], driver.Cues);
        Assert.Equal("hit", EffectKind(await f.RenderedHtmlAsync()));

        f.Localizer.ApplyLanguagePreference("de");
        await f.NavigateToSettingsAndBackAsync();
        Assert.Equal([CyberDefenseSoundCue.Hit], driver.Cues);
        Assert.Equal(0, driver.Active);
        Assert.Single(f.Learner.Attempts);
    }

    [Fact]
    public async Task FailedLearningCommitAndRecoveryDoNotPlayCombatSound()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver));
        await f.StartAsync();
        f.Learner.FailCommit = true;
        await f.SubmitAsync(correct: true);
        Assert.Empty(driver.Cues);
        Assert.Empty(f.Learner.Attempts);

        f.Learner.FailCommit = false;
        await f.InvokeAsync("RecoverFromPersistenceFailureAsync");
        Assert.Single(f.Learner.Attempts);
        Assert.Empty(driver.Cues);
    }

    [Fact]
    public async Task FailedCombatCommitLeavesAnAcceptedAnswerSilent()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver, FailCombatTransaction: true));
        await f.StartAsync();
        await f.SubmitAsync(correct: true);

        var attempt = Assert.Single(f.Learner.Attempts);
        Assert.Null(await f.Store.GetReceiptAsync(attempt.SubmissionId));
        Assert.Empty(driver.Cues);
        Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
    }

    [Fact]
    public async Task SoundDropsPendingReceiptsOnDisableAndBackgroundAndStopsTheCurrentCue()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver,
            CombatEffectClock: new CombatEffectClock()));
        await f.StartAsync();
        await f.SubmitAsync(correct: true);
        Assert.Equal(1, driver.Active);

        var sound = f.SoundFeedback;
        var disabled = FreshPartialBlock("disabled");
        var pending = sound.BeginSubmission(disabled.SubmissionId);
        sound.SetEnabled(false);
        Assert.Equal(0, driver.Active);
        Assert.False(f.Preferences.GetSoundEffectsEnabled());
        Assert.Null(sound.BeginSubmission("while-off"));
        sound.SetEnabled(true);
        sound.PlayCommitted(pending, disabled);
        Assert.Single(driver.Cues);

        var background = FreshPartialBlock("background");
        pending = sound.BeginSubmission(background.SubmissionId);
        await f.Dispatch(() => f.Session.SetAppForeground(false));
        Assert.Null(sound.BeginSubmission("while-backgrounded"));
        await f.Dispatch(() => f.Session.SetAppForeground(true));
        sound.PlayCommitted(pending, background);
        Assert.Single(driver.Cues);

        var foreground = FreshPartialBlock("foreground");
        sound.PlayCommitted(sound.BeginSubmission(foreground.SubmissionId), foreground);
        Assert.Equal(1, driver.Active);
        await f.Dispatch(() => f.Session.SetAppForeground(false));
        Assert.Equal(0, driver.Active);
        await f.Dispatch(() => f.Session.SetAppForeground(true));
        Assert.Equal([CyberDefenseSoundCue.Hit, CyberDefenseSoundCue.ShieldAndDamage], driver.Cues);
    }

    [Fact]
    public async Task OnlyTheLatestMatchingFreshReceiptPlaysOnce_AndPlaybackIsBounded()
    {
        var driver = new RecordingSoundDriver();
        var clock = new CombatEffectClock();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver, CombatEffectClock: clock));
        var sound = f.SoundFeedback;

        var stale = FreshPartialBlock("stale");
        var staleSubmission = sound.BeginSubmission(stale.SubmissionId);
        var fresh = FreshPartialBlock("fresh");
        var freshSubmission = sound.BeginSubmission(fresh.SubmissionId);
        sound.PlayCommitted(staleSubmission, stale);
        sound.PlayCommitted(null, fresh);
        Assert.Empty(driver.Cues);

        sound.PlayCommitted(freshSubmission, fresh);
        sound.PlayCommitted(freshSubmission, fresh);
        sound.PlayCommitted(sound.BeginSubmission(fresh.SubmissionId),
            CyberDefenseConsumptionResult.AlreadyConsumed(fresh.Receipt!));
        sound.PlayCommitted(sound.BeginSubmission("uncommitted"),
            CyberDefenseConsumptionResult.UncommittedLearnerAttempt("uncommitted"));
        Assert.Equal([CyberDefenseSoundCue.ShieldAndDamage], driver.Cues);

        var next = FreshPartialBlock("next");
        sound.PlayCommitted(sound.BeginSubmission(next.SubmissionId), next);
        Assert.Equal(2, driver.Cues.Count);
        Assert.Equal(1, driver.PeakActive);
        Assert.Equal(1, clock.Pending);
        clock.Advance(750);
        Assert.Equal(0, driver.Active);
        Assert.Equal(0, clock.Pending);
    }

    [Fact]
    public async Task InterruptionAndBackendFailureNeverReplayOrChangeAnAcceptedAnswer()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver));
        await f.StartAsync();
        await f.SubmitAsync(correct: true);
        driver.Interrupt();
        Assert.Equal(0, driver.Active);
        Assert.Single(driver.Cues);

        driver.Unavailable = true;
        await f.SubmitAsync(correct: true);
        Assert.Equal(2, f.Learner.Attempts.Count);
        Assert.Equal(1, (await f.Store.GetRunStateAsync()).OpponentIndex);
        Assert.Equal("defeat", EffectKind(await f.RenderedHtmlAsync()));
        Assert.True(f.Session.IsTimingActive);
        driver.Unavailable = false;
        Assert.Single(driver.Cues);
    }

    [Theory]
    [InlineData(CyberDefenseSoundCue.Hit, 94)]
    [InlineData(CyberDefenseSoundCue.CriticalHit, 143)]
    [InlineData(CyberDefenseSoundCue.Damage, 138)]
    [InlineData(CyberDefenseSoundCue.Shield, 128)]
    [InlineData(CyberDefenseSoundCue.ShieldAndDamage, 246)]
    [InlineData(CyberDefenseSoundCue.EnemyDefeat, 222)]
    [InlineData(CyberDefenseSoundCue.BossDefeat, 320)]
    public void SyntheticClipsHaveBoundedLevelAndZeroEndpoints(CyberDefenseSoundCue cue, int milliseconds)
    {
        short[] samples = CyberDefenseSoundClip.Synthesize(cue);
        Assert.Equal(milliseconds * 24, samples.Length);
        Assert.Equal(0, samples[0]);
        Assert.Equal(0, samples[^1]);
        Assert.InRange(samples.Max(sample => Math.Abs((int)sample)), 1_000, 12_500);
    }

    private static CyberDefenseConsumptionResult FreshPartialBlock(string id)
    {
        var transition = new CyberDefenseCombatTransitionResult(false, 0, 0, 0, 5, 2, 0, 0, 0,
            false, false, false, CyberDefenseRunState.InitialRun(), isShieldAbsorbed: true, absorbedEnemyDamage: 3);
        return CyberDefenseConsumptionResult.Success(CyberDefenseReceiptRecord.CreateApplied(id,
            "1+1", false, true, 1_000, 0, DateTimeOffset.UnixEpoch, transition));
    }

    private sealed class RecordingSoundDriver : ICyberDefenseSoundDriver
    {
        public List<CyberDefenseSoundCue> Cues { get; } = [];
        public int Active { get; private set; }
        public int PeakActive { get; private set; }
        public bool Unavailable { get; set; }
        private Lease? _current;

        public IDisposable Start(CyberDefenseSoundCue cue)
        {
            if (Unavailable) throw new InvalidOperationException("Synthetic playback failure");
            Cues.Add(cue);
            Active++;
            PeakActive = Math.Max(PeakActive, Active);
            return _current = new Lease(this);
        }

        public void Interrupt() => _current?.Dispose();

        private sealed class Lease(RecordingSoundDriver owner) : IDisposable
        {
            private int _closed;

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _closed, 1) == 0) owner.Active--;
            }
        }
    }

    [Fact]
    public async Task FreshNonlethalHit_ReactsOnceWithoutHoldingTheNextQuestion()
    {
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5));
        await f.StartAsync();
        long fact = f.Session.FactInstanceRevision;
        await f.SubmitAsync(correct: true);

        Assert.Equal(fact + 1, f.Session.FactInstanceRevision);
        Assert.True(f.Session.IsTimingActive);
        var first = await f.RenderedHtmlAsync();
        Assert.Equal("hit", EffectKind(first));
        Assert.DoesNotContain("combat-vfx-defeated-art", first);
        Assert.Contains(">-1<", first);
        Assert.Contains("-1 HP", first);

        f.Localizer.ApplyLanguagePreference("de");
        var relocalized = await f.RenderedHtmlAsync();
        Assert.Equal(EffectIdentity(first), EffectIdentity(relocalized));
        Assert.Single(f.Learner.Attempts);
    }

    [Fact]
    public async Task NormalDefeat_ShowsTheDefeatedArtSeparatelyFromTheNextOpponent()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver));
        await f.StartAsync();
        int hits = (await f.Store.GetRunStateAsync()).CurrentOpponent.CurrentHp;
        for (int i = 0; i < hits; i++) await f.SubmitAsync(correct: true);

        var html = await f.RenderedHtmlAsync();
        Assert.Equal("defeat", EffectKind(html));
        Assert.Equal(CyberDefenseSoundCue.EnemyDefeat, driver.Cues[^1]);
        Assert.Matches("<img[^>]*src=\"images/cyber-defense/glitch-drone.svg\"[^>]*class=\"[^\"]*combat-vfx-defeated-art", html);
        Assert.Matches("<img[^>]*src=\"images/cyber-defense/data-leech.svg\"[^>]*class=\"scene-opponent-image[^\"]*\"", html);
        Assert.DoesNotContain("opponent-hit-recoil", html);
        Assert.Equal(1, (await f.Store.GetRunStateAsync()).OpponentIndex);
        Assert.True(f.Session.IsTimingActive);
    }

    [Fact]
    public async Task WrongAnswerWithoutAbsorption_ShowsDamageAndNoShield()
    {
        var clock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, SoundDriver: driver, CombatEffectClock: clock));
        await f.StartAsync();
        var before = await f.Store.GetRunStateAsync();
        var submission = f.SubmitAsync(correct: false);
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));

        var html = await f.RenderedHtmlAsync();
        int damage = before.PlayerCurrentHp - (await f.Store.GetRunStateAsync()).PlayerCurrentHp;
        Assert.True(damage > 0);
        Assert.Equal("damage", EffectKind(html));
        Assert.Equal([CyberDefenseSoundCue.Damage], driver.Cues);
        Assert.Contains($">-{damage}<", html);
        Assert.Contains($"-{damage} HP", html);
        Assert.DoesNotContain("combat-vfx-shield", html);
        Assert.DoesNotContain("feedback-incorrect", html);

        await f.Dispatch(() => clock.Advance(420));
        await submission.WaitAsync(Timeout);
        var feedbackHtml = await f.RenderedHtmlAsync();
        Assert.DoesNotContain("data-combat-effect=", feedbackHtml);
        Assert.Contains("feedback-incorrect", feedbackHtml);
    }

    [Fact]
    public async Task ActualFirewallAbsorption_ShowsTheShieldWithoutAnHpLoss()
    {
        var clock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 20, SeedCombat: SeedShieldAsync, SoundDriver: driver, CombatEffectClock: clock));
        await f.StartAsync();
        int hp = (await f.Store.GetRunStateAsync()).PlayerCurrentHp;
        var submission = f.SubmitAsync(correct: false);
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"shield\"", StringComparison.Ordinal));

        var html = await f.RenderedHtmlAsync();
        Assert.Equal("shield", EffectKind(html));
        Assert.Equal([CyberDefenseSoundCue.Shield], driver.Cues);
        Assert.Contains("combat-vfx-shield-icon", html);
        Assert.Contains("BLOCKED", html);
        Assert.DoesNotContain("combat-vfx-loss", html);
        Assert.DoesNotContain("feedback-incorrect", html);
        Assert.Equal(hp, (await f.Store.GetRunStateAsync()).PlayerCurrentHp);

        await f.Dispatch(() => clock.Advance(420));
        await submission.WaitAsync(Timeout);
        Assert.Contains("feedback-incorrect", await f.RenderedHtmlAsync());
    }

    [Fact]
    public async Task CriticalReceipt_UsesASeparateBurstAndItsActuallyAppliedDamage()
    {
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 20, SeedCombat: SeedCriticalAsync, SoundDriver: driver));
        await f.StartAsync();
        int before = (await f.Store.GetRunStateAsync()).CurrentOpponent.CurrentHp;
        await f.SubmitAsync(correct: true);

        var html = await f.RenderedHtmlAsync();
        int appliedDamage = before - (await f.Store.GetRunStateAsync()).CurrentOpponent.CurrentHp;
        Assert.True(appliedDamage > 1);
        Assert.Equal("critical", EffectKind(html));
        Assert.Equal([CyberDefenseSoundCue.CriticalHit], driver.Cues);
        Assert.Contains("combat-vfx-energy-core", html);
        Assert.Contains("opponent-crit-recoil", html);
        Assert.Contains($">-{appliedDamage}<", html);
        Assert.Contains($"-{appliedDamage} HP", html);
    }

    [Fact]
    public void EffectProjection_AcceptsCombinedDefenseOutcomes_AndRejectsAnAlreadyConsumedReceipt()
    {
        var run = CyberDefenseRunState.InitialRun();
        var transition = new CyberDefenseCombatTransitionResult(false, 0, 0, 0, 5, 2, 0, 0, 0,
            false, false, false, run, isShieldAbsorbed: true, absorbedEnemyDamage: 3);
        var receipt = CyberDefenseReceiptRecord.CreateApplied("combined-defense", "1+1", false, true, 1000, 0,
            DateTimeOffset.UnixEpoch, transition);

        var effect = Assert.IsType<CyberDefenseCombatVisual>(
            CyberDefenseCombatVisual.FromConsumption(CyberDefenseConsumptionResult.Success(receipt), 1));
        Assert.Equal("shield-damage", effect.Kind);
        Assert.Equal(3, effect.AbsorbedDamage);
        Assert.Equal(2, effect.PlayerDamage);
        Assert.Null(CyberDefenseCombatVisual.FromConsumption(CyberDefenseConsumptionResult.AlreadyConsumed(receipt), 2));
    }

    [Fact]
    public async Task RapidCommittedHits_ReplaceThePreviousEffect_AndHomeRemountDoesNotReplayIt()
    {
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5));
        await f.StartAsync();
        await f.SubmitAsync(correct: true);
        var first = EffectIdentity(await f.RenderedHtmlAsync());
        await f.SubmitAsync(correct: true);
        var second = EffectIdentity(await f.RenderedHtmlAsync());
        Assert.NotEqual(first, second);

        await f.NavigateToSettingsAndBackAsync();
        Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
        Assert.Equal(2, f.Learner.Attempts.Count);
    }

    [Fact]
    public async Task EffectExpiry_Pause_Reset_AndDisposal_CancelOnlyTheDecoration()
    {
        var clock = new CombatEffectClock();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, CombatEffectClock: clock));
        await f.StartAsync();
        await f.SubmitAsync(correct: true);
        await f.Dispatch(() => clock.Advance(200));
        await f.SubmitAsync(correct: true);
        string second = EffectIdentity(await f.RenderedHtmlAsync());
        Assert.Equal(1, clock.Pending);

        // The first timer would have expired by now. It cannot remove its replacement.
        await f.Dispatch(() => clock.Advance(250));
        Assert.Equal(second, EffectIdentity(await f.RenderedHtmlAsync()));
        await f.Dispatch(() => clock.Advance(440));
        await WaitUntilAsync(async () => !(await f.RenderedHtmlAsync()).Contains("data-combat-effect=", StringComparison.Ordinal));
        Assert.True(f.Session.IsTimingActive);

        await f.SubmitAsync(correct: true);
        Assert.Equal(1, clock.Pending);
        await f.OpenMenuAsync();
        Assert.Equal(0, clock.Pending);
        await f.StartAsync();
        Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());

        await f.SubmitAsync(correct: true);
        await f.DispatchAsync(() => f.Session.ResetLearningProgressAsync(startTiming: false));
        await f.StartAsync();
        Assert.Equal(0, clock.Pending);
        Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
        await f.UnmountAsync();
        Assert.Equal(0, clock.Pending);
        await f.MountAsync();
        Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
    }

    [Fact]
    public async Task FreshBossRecap_ShowsTheBossAndImmediateContinue_AndRecoveryDoesNotReplayTheEffect()
    {
        var clock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using var f = await CreateFixtureAsync(new(PlayerLevel: 5, PendingBossVictory: true, SoundDriver: driver, CombatEffectClock: clock));
        await f.StartAsync();
        var submission = f.SubmitAsync(correct: true);
        try
        {
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
            var effectHtml = await f.RenderedHtmlAsync();
            Assert.Equal("boss-defeat", EffectKind(effectHtml));
            Assert.Equal([CyberDefenseSoundCue.BossDefeat], driver.Cues);
            Assert.Matches("<img[^>]*src=\"images/cyber-defense/nexus-overlord.svg\"[^>]*class=\"[^\"]*combat-vfx-defeated-art", effectHtml);
            Assert.DoesNotContain("combat-ceremony-overlay", effectHtml);

            await f.Dispatch(() => clock.Advance(820));
            await WaitForRecap(f);
            var recapHtml = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("data-combat-effect=", recapHtml);
            Assert.Contains("Boss defeated!", recapHtml);
            Assert.True(f.Ceremony.CanContinue);
            Assert.Contains("ceremony-continue", recapHtml);

            await f.Dispatch(() => f.Session.SetAppForeground(false));
            await submission.WaitAsync(Timeout);
            await f.Dispatch(() => f.Session.SetAppForeground(true));
            await WaitForRecap(f);
            Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
            Assert.Equal([CyberDefenseSoundCue.BossDefeat], driver.Cues);
            Assert.True(f.Ceremony.CanContinue);
            await f.InvokeAsync("HandleCeremonyContinue", f.Ceremony.PresentationId);
            Assert.Single(f.Learner.Attempts);
        }
        finally
        {
            f.Ceremony.Cancel();
            clock.Advance(5000);
            await submission.WaitAsync(Timeout);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChromiumSamplesCombatFramesAndKeepsControlsInPlace(bool reducedMotion)
    {
        var scenarios = new List<ChromiumLayoutHarness.Scenario>();
        void Add(string kind, string markup, string language, params (int Width, int Height, string Theme, bool LargeText)[] screens)
        {
            var html = InlineOpponentArtwork(markup);
            foreach (var (width, height, theme, largeText) in screens)
                scenarios.Add(new($"{kind}/{width}x{height}/{theme}", "combat-vfx", width, height, language, theme, largeText, html, null));
        }

        var hitClock = new CombatEffectClock();
        await using (var f = await CreateFixtureAsync(new(PlayerLevel: 5, CombatEffectClock: hitClock)))
        {
            await f.StartAsync();
            await f.SubmitAsync(correct: true);
            Add("hit", await f.RenderedHtmlAsync(), "en", (320, 568, "light", true), (360, 480, "dark", false));
            await f.SubmitAsync(correct: true);
            Add("defeat", await f.RenderedHtmlAsync(), "en", (360, 640, "dark", true), (640, 360, "light", true));
            var wrong = f.SubmitAsync(correct: false);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));
            Add("damage", await f.RenderedHtmlAsync(), "en", (320, 568, "light", true), (640, 360, "dark", true));
            await f.Dispatch(() => hitClock.Advance(420));
            await wrong.WaitAsync(Timeout);
        }

        await using (var f = await CreateFixtureAsync(new(Language: "ru", PlayerLevel: 20, SeedCombat: SeedCriticalAsync)))
        {
            await f.StartAsync();
            await f.SubmitAsync(correct: true);
            Add("critical", await f.RenderedHtmlAsync(), "ru", (320, 568, "dark", true), (384, 720, "light", true));
        }

        var shieldClock = new CombatEffectClock();
        await using (var f = await CreateFixtureAsync(new(Language: "de", PlayerLevel: 20, SeedCombat: SeedShieldAsync, CombatEffectClock: shieldClock)))
        {
            await f.StartAsync();
            var wrong = f.SubmitAsync(correct: false);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"shield\"", StringComparison.Ordinal));
            Add("shield", await f.RenderedHtmlAsync(), "de", (360, 640, "dark", true), (384, 720, "light", true));
            await f.Dispatch(() => shieldClock.Advance(420));
            await wrong.WaitAsync(Timeout);
        }

        var bossClock = new CombatEffectClock();
        await using (var f = await CreateFixtureAsync(new(Language: "de", PlayerLevel: 5, PendingBossVictory: true, CombatEffectClock: bossClock)))
        {
            await f.StartAsync();
            var submission = f.SubmitAsync(correct: true);
            try
            {
                await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
                Add("boss-defeat", await f.RenderedHtmlAsync(), "de", (320, 568, "light", true), (640, 360, "dark", true));
                await f.Dispatch(() => bossClock.Advance(820));
                await WaitForRecap(f);
                Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
                Assert.True(f.Ceremony.CanContinue);
                Assert.False(submission.IsCompleted);
                await f.InvokeAsync("HandleCeremonyContinue", f.Ceremony.PresentationId);
                await submission.WaitAsync(Timeout);
            }
            finally
            {
                f.Ceremony.Cancel();
                bossClock.Advance(5000);
            }
        }

        var results = await ChromiumLayoutHarness.RunAsync(scenarios, reducedMotion, _suite.CreateTempDirectory());
        foreach (var result in results)
        {
            string id = result.GetProperty("id").GetString()!;
            string kind = id.Split('/')[0];
            var probe = result.GetProperty("probe");
            Assert.True(probe.GetProperty("present").GetBoolean(), id);
            Assert.Equal(kind, probe.GetProperty("kind").GetString());
            Assert.Equal(reducedMotion, result.GetProperty("reducedMotion").GetBoolean());
            Assert.Equal("none", probe.GetProperty("pointerEvents").GetString());
            foreach (string check in new[] { "contained", "stableGeometry", "artReady", "noHorizontalOverflow" })
                Assert.True(probe.GetProperty(check).GetBoolean(), $"{id}: {check}");
            Assert.NotEmpty(probe.GetProperty("controls").EnumerateArray());
            bool expectActiveControls = kind is "hit" or "critical" or "defeat";
            Assert.All(probe.GetProperty("controls").EnumerateArray(), control =>
            {
                Assert.Equal(expectActiveControls, control.GetProperty("hit").GetBoolean());
                Assert.Equal(expectActiveControls, control.GetProperty("enabled").GetBoolean());
            });

            (int duration, int particles) = kind switch
            {
                "hit" => (340, 5), "critical" => (460, 8), "defeat" => (580, 9), "boss-defeat" => (820, 12), _ => (420, 0)
            };
            Assert.Equal(kind is "critical" or "boss-defeat", probe.GetProperty("hasCore").GetBoolean());
            Assert.Equal(particles, probe.GetProperty("particleCount").GetInt32());
            Assert.Equal(reducedMotion ? 0 : particles, probe.GetProperty("visibleParticles").GetInt32());
            Assert.Equal(reducedMotion ? 0 : duration, probe.GetProperty("durationMs").GetInt32());

            var impact = probe.GetProperty("impact");
            var spread = probe.GetProperty("spread");
            var settled = probe.GetProperty("settled");
            if (reducedMotion)
            {
                Assert.Equal(impact.GetProperty("ringTransform").GetString(), settled.GetProperty("ringTransform").GetString());
                if (kind is "defeat" or "boss-defeat") Assert.Equal("none", probe.GetProperty("defeatedArtDisplay").GetString());
                continue;
            }

            Assert.True(impact.GetProperty("opacity").GetDouble() >= .75, id);
            Assert.True(settled.GetProperty("opacity").GetDouble() <= .01, $"{id}: settled {settled}");
            Assert.NotEqual(impact.GetProperty("ringTransform").GetString(), settled.GetProperty("ringTransform").GetString());
            if (particles > 0)
            {
                Assert.NotEqual(impact.GetProperty("sparkTransform").GetString(), spread.GetProperty("sparkTransform").GetString());
                Assert.True(spread.GetProperty("sparkVisibility").GetDouble() > .85, id);
            }
            if (kind is "defeat" or "boss-defeat")
            {
                Assert.True(impact.GetProperty("artOpacity").GetDouble() > .6, id);
                Assert.Equal(0, settled.GetProperty("artOpacity").GetDouble());
                Assert.DoesNotContain("recoil", probe.GetProperty("recoilName").GetString() ?? string.Empty);
            }
            if (kind is "hit" or "critical")
                Assert.NotEqual(impact.GetProperty("opponentTransform").GetString(), settled.GetProperty("opponentTransform").GetString());
        }
    }

    private Task<MenuFixture> CreateFixtureAsync(MenuOptions options) =>
        MenuFixture.CreateAsync(_suite, options with { CombatEffectClock = options.CombatEffectClock ?? new CombatEffectClock() });

    private static async Task SeedShieldAsync(SqliteGameplayStore store) => await store.PurchaseFirewallUpgradeAsync(0, 0);

    private static async Task SeedCriticalAsync(SqliteGameplayStore store)
    {
        await store.PurchaseCriticalStrikeUpgradeAsync(0, 0);
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={store.StoragePath};Pooling=False");
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE gameplay_run_state SET sector = 128, opponent_current_hp = @hp WHERE id = 1;";
        command.Parameters.AddWithValue("@hp", CyberDefenseScalingPolicy.GetNormalMaxHp(128));
        await command.ExecuteNonQueryAsync();

        for (int i = 0; i < CyberDefenseCriticalStrikePolicy.GetTriggerInterval(1) - 1; i++)
        {
            var intent = new CyberDefensePendingIntentRecord($"critical-setup-{i}",
                "1+1", true, true, 1000, 0, DateTimeOffset.UnixEpoch,
                effectiveAttackDamage: 1, boundCriticalStrikeRank: 1, boundOverdriveRank: 0);
            await store.StagePendingIntentAsync(intent);
            await store.ApplyAttemptTransactionAsync(intent);
        }
    }

    private static string InlineOpponentArtwork(string html) =>
        Regex.Replace(html, "src=\"(images/cyber-defense/[a-z-]+\\.svg)\"", match =>
        {
            string[] path = ["src", "MathFirst.App", "wwwroot", .. match.Groups[1].Value.Split('/')];
            var bytes = Encoding.UTF8.GetBytes(ChromiumLayoutHarness.ReadRepositoryFile(path));
            return $"src=\"data:image/svg+xml;base64,{Convert.ToBase64String(bytes)}\"";
        });

    private static Task WaitForRecap(MenuFixture f) =>
        WaitUntilAsync(() => Task.FromResult(f.Ceremony.Stage == CyberDefensePresentationStage.Recap));

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        using var limit = new CancellationTokenSource(Timeout);
        while (!await condition())
            await Task.Delay(1, limit.Token);
    }

    private static string EffectKind(string html) =>
        Assert.Single(Regex.Matches(html, "data-combat-effect=\"([^\"]+)\"")).Groups[1].Value;

    private static string EffectIdentity(string html) =>
        Assert.Single(Regex.Matches(html, "data-combat-effect-id=\"([^\"]+)\"")).Groups[1].Value;

    public void Dispose() => _suite.Dispose();

    internal sealed class CombatEffectClock : TimeProvider
    {
        private readonly List<OneShotTimer> _timers = [];
        private long _elapsed;
        public int Pending => _timers.Count;

        public void Advance(long milliseconds)
        {
            _elapsed += milliseconds;
            foreach (var timer in _timers.Where(t => t.DueAt <= _elapsed).ToArray()) timer.Fire();
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Assert.Equal(global::System.Threading.Timeout.InfiniteTimeSpan, period);
            var timer = new OneShotTimer(_timers, callback, state, _elapsed + (long)dueTime.TotalMilliseconds);
            _timers.Add(timer);
            return timer;
        }

        private sealed class OneShotTimer(List<OneShotTimer> timers, TimerCallback callback, object? state, long dueAt) : ITimer
        {
            public long DueAt { get; } = dueAt;
            public void Fire()
            {
                if (timers.Remove(this)) callback(state);
            }
            public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
            public void Dispose() => timers.Remove(this);
            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
