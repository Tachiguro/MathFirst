namespace MathFirst.Core.Tests.CyberDefense;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using MathFirst.Application;
using MathFirst.Application.Gameplay;
using MathFirst.Application.Persistence;
using MathFirst.Application.Practice;
using MathFirst.Domain;
using MathFirst.Domain.CyberDefense;
using MathFirst.Infrastructure.Sqlite.Gameplay;
using CombatEffectClock = Issue143CombatEffectTests.CombatEffectClock;
using MenuFixture = Issue125GameMenuTests.MenuFixture;
using MenuOptions = Issue125GameMenuTests.MenuOptions;

/// <summary>
/// Issue #152: sequential Cyber Defense combat presentation, uninterrupted gameplay without periodic 20-attempt
/// practice check-ins in active combat, and clean unboxed standalone floating damage numbers.
/// Every test uses synthetic learner/gameplay stores and controlled clocks only; no real learner data or wall-clock sleeps.
/// </summary>
public sealed class Issue152SequentialCombatPresentationTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly Issue125GameMenuTests _suite = new();

    public void Dispose() => _suite.Dispose();

    [Fact]
    public async Task BossDefeat_CompletesOnCombatSurface_RemovesEffect_ThenPresentsSingleRecapWithImmediateContinue()
    {
        var effectClock = new CombatEffectClock();
        var ceremonyClock = new ControlledDelayClock();
        var driver = new RecordingSoundDriver();
        await using var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            PendingBossVictory: true,
            CombatEffectClock: effectClock,
            SoundDriver: driver,
            CeremonyDelay: ceremonyClock.Delay));
        await f.StartAsync();
        var initialRevision = f.Session.FactInstanceRevision;

        var submission = f.SubmitAsync(correct: true);
        try
        {
            // Phase 2 steps 1-2: final committed boss hit shows boss-defeat effect visibly on the combat surface FIRST,
            // never simultaneously with or inside the boss result card.
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
            var duringEffect = await f.RenderedHtmlAsync();

            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);
            Assert.False(f.Ceremony.IsBlocking);
            Assert.Contains("cyber-defense-hud", duringEffect);
            Assert.DoesNotContain("combat-ceremony-overlay", duringEffect);
            Assert.DoesNotContain("feedback-held", duringEffect);
            Assert.Matches(@"<div class=""scene-artwork-wrapper[\s\S]*?data-combat-effect=""boss-defeat""", duringEffect);
            Assert.Matches(@"<img[^>]*src=""images/cyber-defense/nexus-overlord\.svg""[^>]*class=""[^""]*combat-vfx-defeated-art", duringEffect);
            Assert.Contains("HP: 0 / 12", duringEffect);
            Assert.Contains(">-1<", duringEffect);
            Assert.Equal([CyberDefenseSoundCue.BossDefeat], driver.Cues);

            // Input, Enter, Menu and Back remain blocked while the boss-defeat animation runs.
            Assert.False(f.CanOpenGameMenu);
            Assert.True(await f.PressBackAsync());
            await f.PressKeyAsync("Enter");
            await f.InvokeAsync("OpenGameMenu");
            Assert.Equal(PracticeGateState.Running, f.Session.PracticeGate);
            Assert.Equal(initialRevision, f.Session.FactInstanceRevision);

            // Advancing to 1 ms before completion keeps the effect on the combat surface without opening the recap.
            await f.Dispatch(() => effectClock.Advance(819));
            var justBeforeExpiry = await f.RenderedHtmlAsync();
            Assert.Contains("data-combat-effect=\"boss-defeat\"", justBeforeExpiry);
            Assert.DoesNotContain("combat-ceremony-overlay", justBeforeExpiry);
            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);

            // Phase 2 steps 3-5: completing the bounded visual lifetime removes the transient effect and presents
            // ONE persistent boss result card with Continue immediately enabled on first appearance.
            await f.Dispatch(() => effectClock.Advance(1));
            await WaitUntilAsync(() => Task.FromResult(f.Ceremony.Stage == CyberDefensePresentationStage.Recap));
            var onRecap = await f.RenderedHtmlAsync();

            Assert.DoesNotContain("data-combat-effect=", onRecap);
            Assert.Single(Regex.Matches(onRecap, @"class=""combat-ceremony-overlay"""));
            Assert.Single(Regex.Matches(onRecap, @"class=""combat-ceremony-card[^""]*"""));
            Assert.Contains("Boss defeated!", onRecap);
            Assert.Contains("Sector 1 complete", onRecap);
            Assert.True(f.Ceremony.CanContinue);
            Assert.Single(Regex.Matches(onRecap, "ceremony-continue"));
            Assert.False(submission.IsCompleted, "Animation completion must never acknowledge the receipt or advance gameplay.");
            Assert.Equal(initialRevision, f.Session.FactInstanceRevision);

            // Revalidation ticks keep the single persistent recap open without replaying effects or auto-advancing.
            var tick = await ceremonyClock.NextAsync();
            Assert.Equal(CyberDefensePresentationSequence.RevalidationInterval, tick.Duration);
            tick.Release();
            await ceremonyClock.NextAsync();
            Assert.Equal(CyberDefensePresentationStage.Recap, f.Ceremony.Stage);
            Assert.True(f.Ceremony.CanContinue);

            // Phase 2 step 6: explicit valid acknowledgement advances once with zero duplicate rewards or receipts.
            var xpBeforeContinue = (await f.Store.GetProgressionAsync()).CumulativeXp;
            var presentationId = f.Ceremony.PresentationId;
            await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => f.InvokeAsync("HandleCeremonyContinue", presentationId)));
            await submission.WaitAsync(Timeout);

            Assert.Equal(initialRevision + 1, f.Session.FactInstanceRevision);
            Assert.False(f.Ceremony.IsBlocking);
            Assert.Equal(xpBeforeContinue, (await f.Store.GetProgressionAsync()).CumulativeXp);
            Assert.Single(f.Learner.Attempts);
            Assert.Equal([CyberDefenseSoundCue.BossDefeat], driver.Cues);

            var nextWaveHtml = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("combat-ceremony-overlay", nextWaveHtml);
            Assert.DoesNotContain("data-combat-effect=", nextWaveHtml);
            Assert.Contains("SECTOR 2", nextWaveHtml);
        }
        finally
        {
            f.Ceremony.Cancel();
            effectClock.Advance(5000);
            await submission.WaitAsync(Timeout);
        }
    }

    [Fact]
    public async Task IncorrectAnswer_ShowsDamageOnCombatSurfaceFirst_RemovesEffect_ThenShowsEducationalFeedback()
    {
        var effectClock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            CombatEffectClock: effectClock,
            SoundDriver: driver));
        await f.StartAsync();
        var hpBefore = (await f.Store.GetRunStateAsync()).PlayerCurrentHp;
        var initialFact = f.Session.CurrentFact!;
        var initialRevision = f.Session.FactInstanceRevision;

        var submission = f.SubmitAsync(correct: false);
        try
        {
            // Phase 3 steps 1-2: incoming damage effect appears visibly on the combat surface before feedback covers it.
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));
            var duringEffect = await f.RenderedHtmlAsync();
            var hpAfter = (await f.Store.GetRunStateAsync()).PlayerCurrentHp;
            var damage = hpBefore - hpAfter;
            Assert.True(damage > 0);

            Assert.Contains("cyber-defense-hud", duringEffect);
            Assert.DoesNotContain("feedback-dialog", duringEffect);
            Assert.Matches(@"<div class=""scene-artwork-wrapper[\s\S]*?data-combat-effect=""damage""", duringEffect);
            Assert.Contains($">-{damage}<", duringEffect);
            Assert.Contains($"{hpAfter} / 100", duringEffect);
            Assert.Equal([CyberDefenseSoundCue.Damage], driver.Cues);

            // Math surface is inert and acknowledgement cannot bypass the visual phase early.
            Assert.Matches(@"<div class=""practice-layout""[^>]*\binert\b", duringEffect);
            await f.InvokeAsync("AdvanceAsync");
            await f.PressKeyAsync("Enter");
            Assert.True( await f.PressBackAsync());
            Assert.Equal(initialRevision, f.Session.FactInstanceRevision);

            await f.Dispatch(() => effectClock.Advance(419));
            Assert.DoesNotContain("feedback-dialog", await f.RenderedHtmlAsync());

            // Phase 3 steps 3-4: effect completes and is removed; required educational feedback appears cleanly.
            await f.Dispatch(() => effectClock.Advance(1));
            await submission.WaitAsync(Timeout);

            var onFeedback = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("data-combat-effect=", onFeedback);
            Assert.Contains("feedback-dialog feedback-incorrect", onFeedback);
            Assert.Contains($"Correct answer: {initialFact.CorrectResult}", onFeedback);
            Assert.Contains("Your answer:", onFeedback);
            Assert.Equal(SessionInteractionState.IncorrectFeedback, f.Session.InteractionState);
            Assert.Equal(initialRevision, f.Session.FactInstanceRevision);

            await f.InvokeAsync("AdvanceAsync");
            Assert.Equal(initialRevision + 1, f.Session.FactInstanceRevision);
            Assert.Equal(SessionInteractionState.AwaitingAnswer, f.Session.InteractionState);
            Assert.Single(f.Learner.Attempts);
        }
        finally
        {
            effectClock.Advance(5000);
            await submission.WaitAsync(Timeout);
        }
    }

    [Fact]
    public async Task ShieldAbsorption_Timeout_AndRepeatedErrorTeaching_SequenceIncomingEffectBeforeFeedback()
    {
        var effectClock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 20,
            SeedCombat: static store => store.PurchaseFirewallUpgradeAsync(0, 0),
            CombatEffectClock: effectClock,
            SoundDriver: driver));
        await f.StartAsync();
        var initialHp = (await f.Store.GetRunStateAsync()).PlayerCurrentHp;

        // 1. Shield absorption on wrong answer: shield VFX on combat surface first, then educational feedback.
        var shieldSubmission = f.SubmitAsync(correct: false);
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"shield\"", StringComparison.Ordinal));
        var duringShield = await f.RenderedHtmlAsync();
        Assert.Contains("cyber-defense-hud", duringShield);
        Assert.Contains("combat-vfx-shield-icon", duringShield);
        Assert.DoesNotContain("combat-vfx-loss", duringShield);
        Assert.DoesNotContain("feedback-dialog", duringShield);
        Assert.Equal(initialHp, (await f.Store.GetRunStateAsync()).PlayerCurrentHp);

        await f.Dispatch(() => effectClock.Advance(420));
        await shieldSubmission.WaitAsync(Timeout);
        var afterShield = await f.RenderedHtmlAsync();
        Assert.DoesNotContain("data-combat-effect=", afterShield);
        Assert.Contains("feedback-dialog feedback-incorrect", afterShield);
        await f.InvokeAsync("AdvanceAsync");

        // 2. Timeout commit: incoming damage VFX on combat surface first, then TimeoutFeedback ("Time expired.").
        var timeoutFact = f.Session.CurrentFact!;
        await f.DispatchAsync(async () =>
        {
            f.Learner.FailCommit = true;
            var eval = f.Session.RecordTimeout();
            await f.Session.CommitCurrentEvaluationAsync();
            var coordinator = (ICyberDefenseCombatCoordinator)f.Property("CombatCoordinator")!;
            await coordinator.StageIntentAsync(
                eval.ChangeSet.SubmissionId,
                eval.ChangeSet.Attempt.FactId,
                isCorrect: false,
                latencyMs: eval.LatencyMs,
                isEligibleAtSubmission: true,
                effectiveAttackDamage: 1,
                boundCriticalStrikeRank: 0,
                boundOverdriveRank: 0,
                practicePosition: eval.ChangeSet.Attempt.PracticePosition);
            f.Learner.FailCommit = false;
        });

        var timeoutRecovery = f.InvokeAsync("RecoverFromPersistenceFailureAsync");
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));
        var duringTimeoutEffect = await f.RenderedHtmlAsync();
        Assert.Contains("cyber-defense-hud", duringTimeoutEffect);
        Assert.DoesNotContain("feedback-timeout", duringTimeoutEffect);

        await f.Dispatch(() => effectClock.Advance(420));
        await timeoutRecovery.WaitAsync(Timeout);
        var afterTimeoutEffect = await f.RenderedHtmlAsync();
        Assert.DoesNotContain("data-combat-effect=", afterTimeoutEffect);
        Assert.Contains("feedback-dialog feedback-timeout", afterTimeoutEffect);
        Assert.Contains("Time expired.", afterTimeoutEffect);
        Assert.Contains($"Correct answer: {timeoutFact.CorrectResult}", afterTimeoutEffect);
        await f.InvokeAsync("AdvanceAsync");

        // 3. Repeated error on the same fact (TeachingIntervention): incoming damage precedes teaching dialog.
        var targetFactId = f.Session.CurrentFact!.Id;
        var firstMiss = f.SubmitAsync(correct: false);
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=", StringComparison.Ordinal));
        await f.Dispatch(() => effectClock.Advance(420));
        await firstMiss.WaitAsync(Timeout);
        await f.InvokeAsync("AdvanceAsync");

        for (int guard = 0; guard < 12 && f.Session.CurrentFact!.Id != targetFactId; guard++)
        {
            await f.SubmitAsync(correct: true);
        }
        Assert.Equal(targetFactId, f.Session.CurrentFact!.Id);

        var teachingMiss = f.SubmitAsync(correct: false);
        await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));
        var duringTeachingEffect = await f.RenderedHtmlAsync();
        Assert.Contains("cyber-defense-hud", duringTeachingEffect);
        Assert.DoesNotContain("teaching-dialog", duringTeachingEffect);

        await f.Dispatch(() => effectClock.Advance(420));
        await teachingMiss.WaitAsync(Timeout);
        var onTeaching = await f.RenderedHtmlAsync();
        Assert.DoesNotContain("data-combat-effect=", onTeaching);
        Assert.Contains("teaching-dialog", onTeaching);
    }

    [Fact]
    public async Task PlayerDefeat_SequencesFatalDamageOnCombatSurface_ThenSystemRestart_ThenIncorrectFeedback()
    {
        var effectClock = new CombatEffectClock();
        var ceremonyClock = new ControlledDelayClock();
        await using var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            SeedCombat: SeedNearDefeatAsync,
            CombatEffectClock: effectClock,
            CeremonyDelay: ceremonyClock.Delay));
        await f.StartAsync();
        var initialRevision = f.Session.FactInstanceRevision;

        var submission = f.SubmitAsync(correct: false);
        try
        {
            // 1. Fatal incoming damage plays visibly on the combat surface with player HP at 0 / 100 before SystemOverload.
            await WaitUntilAsync(async () =>
                (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal) ||
                f.Ceremony.IsBlocking);
            var duringFatalDamage = await f.RenderedHtmlAsync();
            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);
            Assert.Contains("data-combat-effect=\"damage\"", duringFatalDamage);
            Assert.Contains("cyber-defense-hud", duringFatalDamage);
            Assert.Contains("0 / 100", duringFatalDamage);
            Assert.DoesNotContain("combat-ceremony-overlay", duringFatalDamage);
            Assert.DoesNotContain("feedback-dialog", duringFatalDamage);

            // 2. Completing the 420 ms damage effect removes it and opens SystemOverload (terminal summary & restart gate).
            await f.Dispatch(() => effectClock.Advance(420));
            await WaitUntilAsync(() => Task.FromResult(f.Ceremony.Stage == CyberDefensePresentationStage.SystemOverload));
            var onSystemOverload = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("data-combat-effect=", onSystemOverload);
            Assert.Contains("combat-ceremony-overlay", onSystemOverload);
            Assert.Contains("System Overload", onSystemOverload);
            Assert.False(f.Ceremony.CanContinue);

            var reveal = await ceremonyClock.NextAsync();
            Assert.Equal(CyberDefensePresentationSequence.ContinueRevealDelay, reveal.Duration);
            reveal.Release();
            await WaitUntilAsync(() => Task.FromResult(f.Ceremony.CanContinue));

            // 3. Acknowledging SystemOverload reveals required mathematical feedback with no competing effect.
            await f.InvokeAsync("HandleCeremonyContinue", f.Ceremony.PresentationId);
            await submission.WaitAsync(Timeout);

            var onFeedback = await f.RenderedHtmlAsync();
            Assert.False(f.Ceremony.IsBlocking);
            Assert.DoesNotContain("combat-ceremony-overlay", onFeedback);
            Assert.DoesNotContain("data-combat-effect=", onFeedback);
            Assert.Contains("feedback-dialog feedback-incorrect", onFeedback);
            Assert.Equal(initialRevision, f.Session.FactInstanceRevision);

            // 4. Acknowledging feedback resumes uninterrupted in rebooted Sector 1 (100 / 100 HP).
            await f.InvokeAsync("AdvanceAsync");
            Assert.Equal(initialRevision + 1, f.Session.FactInstanceRevision);
            var rebootedHtml = await f.RenderedHtmlAsync();
            Assert.Contains("100 / 100", rebootedHtml);
            Assert.DoesNotContain("checkin-dialog", rebootedHtml);
        }
        finally
        {
            f.Ceremony.Cancel();
            effectClock.Advance(5000);
            await submission.WaitAsync(Timeout);
        }
    }

    [Fact]
    public async Task TwentyAttemptThreshold_CorrectAnswersInActiveCombat_RunUninterruptedWithoutCheckInDialog_WhilePreservingMenuProgress()
    {
        await using var combat = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            SeedCombat: SeedEnduranceWaveAsync,
            CombatEffectClock: new CombatEffectClock()));
        await combat.StartAsync();

        for (int turn = 1; turn <= 25; turn++)
        {
            await combat.SubmitAsync(correct: true);
            Assert.NotEqual(SessionInteractionState.SessionCheckIn, combat.Session.InteractionState);
            Assert.Equal(SessionInteractionState.AwaitingAnswer, combat.Session.InteractionState);
            var html = await combat.RenderedHtmlAsync();
            Assert.DoesNotContain("checkin-dialog", html);
            Assert.DoesNotContain("Practice Check-in", html);
        }

        Assert.Equal(25, combat.Learner.Attempts.Count);
        Assert.Equal(25, combat.Session.Progression.PracticePosition);
        await combat.OpenMenuAsync();
        await combat.InvokeAsync("ToggleMenuProgress");
        var menuHtml = await combat.RenderedHtmlAsync();
        Assert.Contains("Session Summary", menuHtml);
        Assert.Contains(">25<", menuHtml);
    }

    [Fact]
    public async Task TwentyAttemptThreshold_IncorrectTwentiethAnswerAndCalmMode_SuppressInCombatAndPreserveInCalmMode()
    {
        var effectClock = new CombatEffectClock();
        // Seed high-HP normal enemy so 25 turns stay in active non-boss combat without a boss recap at turn 22.
        await using (var combat = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            SeedCombat: SeedEnduranceWaveAsync,
            CombatEffectClock: effectClock)))
        {
            await combat.StartAsync();
            for (int turn = 1; turn <= 25; turn++)
            {
                bool answerCorrect = turn != 20; // Deliberately test an incorrect 20th attempt as well as 21..25!
                if (answerCorrect)
                {
                    await combat.SubmitAsync(correct: true);
                    await combat.Dispatch(() => effectClock.Advance(700));
                }
                else
                {
                    var wrong = combat.SubmitAsync(correct: false);
                    await WaitUntilAsync(async () => (await combat.RenderedHtmlAsync()).Contains("data-combat-effect=", StringComparison.Ordinal));
                    await combat.Dispatch(() => effectClock.Advance(420));
                    await wrong.WaitAsync(Timeout);
                    await combat.InvokeAsync("AdvanceAsync");
                }

                Assert.NotEqual(SessionInteractionState.SessionCheckIn, combat.Session.InteractionState);
                Assert.Equal(SessionInteractionState.AwaitingAnswer, combat.Session.InteractionState);
                var html = await combat.RenderedHtmlAsync();
                Assert.DoesNotContain("checkin-dialog", html);
                Assert.DoesNotContain("Practice Check-in", html);
            }

            // Underlying learning records and deliberately opened Main Menu progress view remain 100% intact.
            Assert.Equal(25, combat.Learner.Attempts.Count);
            Assert.Equal(25, combat.Session.Progression.PracticePosition);
            await combat.OpenMenuAsync();
            await combat.InvokeAsync("ToggleMenuProgress");
            var menuHtml = await combat.RenderedHtmlAsync();
            Assert.Contains("Session Summary", menuHtml);
            Assert.Contains(">25<", menuHtml);
            Assert.Contains(">24<", menuHtml);
        }

        // Also verify a correct 20th attempt in active Cyber Defense combat never triggers SessionCheckIn.
        await using (var combatCorrect20 = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            SeedCombat: SeedEnduranceWaveAsync,
            CombatEffectClock: new CombatEffectClock())))
        {
            await combatCorrect20.StartAsync();
            for (int turn = 1; turn <= 20; turn++)
            {
                await combatCorrect20.SubmitAsync(correct: true);
                Assert.Equal(SessionInteractionState.AwaitingAnswer, combatCorrect20.Session.InteractionState);
            }
            Assert.DoesNotContain("checkin-dialog", await combatCorrect20.RenderedHtmlAsync());
            Assert.Equal(20, combatCorrect20.Learner.Attempts.Count);
        }

        // Non-combat Calm Mode preserves the 20-attempt SessionCheckIn summary dialog unchanged.
        await using (var calm = await MenuFixture.CreateAsync(_suite, new(CyberDefense: false)))
        {
            await calm.StartAsync();
            for (int turn = 1; turn <= 19; turn++)
            {
                await calm.SubmitAsync(correct: true);
                Assert.Equal(SessionInteractionState.AwaitingAnswer, calm.Session.InteractionState);
            }

            await calm.SubmitAsync(correct: true);
            Assert.Equal(SessionInteractionState.SessionCheckIn, calm.Session.InteractionState);
            var calmHtml = await calm.RenderedHtmlAsync();
            Assert.Contains("checkin-dialog", calmHtml);
            Assert.Contains("Practice Check-in", calmHtml);
            await calm.InvokeAsync("KeepGoingAsync");
            Assert.Equal(SessionInteractionState.AwaitingAnswer, calm.Session.InteractionState);
        }
    }

    [Fact]
    public async Task LifecycleInterruptions_DuringSequencedEffects_CancelCleanlyAndRecoverWithoutReplayingStaleEffects()
    {
        // 1. Backgrounding during the 820 ms boss-defeat effect cancels the transient effect, holds the answer,
        // and recovers directly to the persistent boss result card on foreground return without replaying VFX/SFX.
        var bossClock = new CombatEffectClock();
        var driver = new RecordingSoundDriver();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            PendingBossVictory: true,
            CombatEffectClock: bossClock,
            SoundDriver: driver)))
        {
            await f.StartAsync();
            var rev = f.Session.FactInstanceRevision;
            var submission = f.SubmitAsync(correct: true);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);

            await f.Dispatch(() => f.Session.SetAppForeground(false));
            await submission.WaitAsync(Timeout);
            Assert.Equal(rev, f.Session.FactInstanceRevision);
            Assert.False(f.Ceremony.IsBlocking);

            await f.Dispatch(() => f.Session.SetAppForeground(true));
            await WaitUntilAsync(() => Task.FromResult(f.Ceremony.Stage == CyberDefensePresentationStage.Recap));
            var recoveredHtml = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("data-combat-effect=", recoveredHtml);
            Assert.Contains("combat-ceremony-overlay", recoveredHtml);
            Assert.True(f.Ceremony.CanContinue);
            Assert.Equal([CyberDefenseSoundCue.BossDefeat], driver.Cues);

            await f.InvokeAsync("HandleCeremonyContinue", f.Ceremony.PresentationId);
            await WaitUntilAsync(() => Task.FromResult(f.Session.FactInstanceRevision == rev + 1));
            Assert.Single(f.Learner.Attempts);
        }

        // 2. Home disposal & remount during the 420 ms incoming damage effect preserves IncorrectFeedback without replay.
        var damageClock = new CombatEffectClock();
        var damageDriver = new RecordingSoundDriver();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            CombatEffectClock: damageClock,
            SoundDriver: damageDriver)))
        {
            await f.StartAsync();
            var rev = f.Session.FactInstanceRevision;
            var submission = f.SubmitAsync(correct: false);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));

            await f.UnmountAsync();
            await submission.WaitAsync(Timeout);
            await f.MountAsync();

            var remountedHtml = await f.RenderedHtmlAsync();
            Assert.DoesNotContain("data-combat-effect=", remountedHtml);
            Assert.Contains("feedback-dialog feedback-incorrect", remountedHtml);
            Assert.Equal(rev, f.Session.FactInstanceRevision);
            Assert.Equal([CyberDefenseSoundCue.Damage], damageDriver.Cues);

            await f.InvokeAsync("AdvanceAsync");
            Assert.Equal(rev + 1, f.Session.FactInstanceRevision);
        }

        // 3. Learner/gameplay reset during a sequenced boss-defeat effect cancels cleanly without opening a stale recap.
        var resetClock = new CombatEffectClock();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(
            PlayerLevel: 5,
            PendingBossVictory: true,
            CombatEffectClock: resetClock)))
        {
            await f.StartAsync();
            var submission = f.SubmitAsync(correct: true);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);

            await f.DispatchAsync(async () =>
            {
                await f.Session.ResetLearningProgressAsync(startTiming: false);
                var reset = await f.Store.BeginOrGetResetIntentAsync();
                await f.Store.ResetGameplayStateAsync(reset.TargetEpoch);
                await f.Store.ClearResetIntentAsync(reset.TargetEpoch);
            });
            await f.Dispatch(() => resetClock.Advance(820));
            await submission.WaitAsync(Timeout);

            Assert.False(f.Ceremony.IsBlocking);
            Assert.Equal(CyberDefensePresentationStage.None, f.Ceremony.Stage);
            Assert.DoesNotContain("data-combat-effect=", await f.RenderedHtmlAsync());
            Assert.DoesNotContain("combat-ceremony-overlay", await f.RenderedHtmlAsync());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChromiumInspectsUnboxedFloatingDamageNumbersAndSequentialMobileStates(bool reducedMotion)
    {
        var scenarios = new List<ChromiumLayoutHarness.Scenario>();
        void Add(string name, string markup, string lang = "en")
        {
            var html = InlineOpponentArtwork(markup);
            scenarios.Add(new($"{name}/320x568/dark", "combat-sequence", 320, 568, lang, "dark", true, html, null));
            scenarios.Add(new($"{name}/360x640/light", "combat-sequence", 360, 640, lang, "light", false, html, null));
        }

        var hitClock = new CombatEffectClock();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(PlayerLevel: 5, CombatEffectClock: hitClock)))
        {
            await f.StartAsync();
            await f.SubmitAsync(correct: true);
            Add("hit", await f.RenderedHtmlAsync());

            await f.SubmitAsync(correct: true);
            Add("defeat", await f.RenderedHtmlAsync());

            var wrong = f.SubmitAsync(correct: false);
            await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"damage\"", StringComparison.Ordinal));
            Add("damage-effect", await f.RenderedHtmlAsync());
            await f.Dispatch(() => hitClock.Advance(420));
            await wrong.WaitAsync(Timeout);
            Add("damage-feedback", await f.RenderedHtmlAsync());
        }

        var critClock = new CombatEffectClock();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(Language: "de", PlayerLevel: 20, SeedCombat: SeedCriticalAsync, CombatEffectClock: critClock)))
        {
            await f.StartAsync();
            await f.SubmitAsync(correct: true);
            Add("critical", await f.RenderedHtmlAsync(), "de");
        }

        var bossClock = new CombatEffectClock();
        await using (var f = await MenuFixture.CreateAsync(_suite, new(PlayerLevel: 5, PendingBossVictory: true, CombatEffectClock: bossClock)))
        {
            await f.StartAsync();
            var sub = f.SubmitAsync(correct: true);
            try
            {
                await WaitUntilAsync(async () => (await f.RenderedHtmlAsync()).Contains("data-combat-effect=\"boss-defeat\"", StringComparison.Ordinal));
                Add("boss-effect", await f.RenderedHtmlAsync());
                await f.Dispatch(() => bossClock.Advance(820));
                await WaitUntilAsync(() => Task.FromResult(f.Ceremony.Stage == CyberDefensePresentationStage.Recap));
                Add("boss-recap", await f.RenderedHtmlAsync());
                await f.InvokeAsync("HandleCeremonyContinue", f.Ceremony.PresentationId);
                await sub.WaitAsync(Timeout);
            }
            finally
            {
                f.Ceremony.Cancel();
                bossClock.Advance(5000);
                await sub.WaitAsync(Timeout);
            }
        }

        var results = await ChromiumLayoutHarness.RunAsync(scenarios, reducedMotion, _suite.CreateTempDirectory());
        foreach (var result in results)
        {
            string id = result.GetProperty("id").GetString()!;
            string stage = id.Split('/')[0];
            var probe = result.GetProperty("probe");
            Assert.True(probe.GetProperty("noHorizontalOverflow").GetBoolean(), id);
            Assert.False(probe.GetProperty("checkinPresent").GetBoolean(), id);
            Assert.Equal(0, probe.GetProperty("badgeElementCount").GetInt32());

            switch (stage)
            {
                case "hit":
                case "critical":
                case "defeat":
                    Assert.True(probe.GetProperty("hudPresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("effectInsideHud").GetBoolean(), id);
                    Assert.False(probe.GetProperty("ceremonyPresent").GetBoolean(), id);
                    Assert.False(probe.GetProperty("feedbackPresent").GetBoolean(), id);
                    AssertUnboxedStandaloneDamage(id, probe, expectCritical: stage == "critical");
                    break;

                case "boss-effect":
                    Assert.True(probe.GetProperty("hudPresent").GetBoolean(), id);
                    Assert.Equal("boss-defeat", probe.GetProperty("effectKind").GetString());
                    Assert.True(probe.GetProperty("effectInsideHud").GetBoolean(), id);
                    Assert.False(probe.GetProperty("effectInsideCeremony").GetBoolean(), id);
                    Assert.False(probe.GetProperty("ceremonyPresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("practiceInert").GetBoolean(), id);
                    AssertUnboxedStandaloneDamage(id, probe, expectCritical: false);
                    break;

                case "boss-recap":
                    Assert.False(probe.GetProperty("effectPresent").GetBoolean(), id);
                    Assert.False(probe.GetProperty("effectInsideCeremony").GetBoolean(), id);
                    Assert.True(probe.GetProperty("ceremonyPresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("ceremonyContinuePresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("ceremonyContinueHit").GetBoolean(), id);
                    break;

                case "damage-effect":
                    Assert.True(probe.GetProperty("hudPresent").GetBoolean(), id);
                    Assert.Equal("damage", probe.GetProperty("effectKind").GetString());
                    Assert.True(probe.GetProperty("effectInsideHud").GetBoolean(), id);
                    Assert.False(probe.GetProperty("effectInsideFeedback").GetBoolean(), id);
                    Assert.False(probe.GetProperty("feedbackPresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("practiceInert").GetBoolean(), id);
                    AssertUnboxedStandaloneDamage(id, probe, expectCritical: false);
                    break;

                case "damage-feedback":
                    Assert.False(probe.GetProperty("effectPresent").GetBoolean(), id);
                    Assert.False(probe.GetProperty("effectInsideFeedback").GetBoolean(), id);
                    Assert.True(probe.GetProperty("feedbackPresent").GetBoolean(), id);
                    Assert.True(probe.GetProperty("feedbackContinueHit").GetBoolean(), id);
                    break;
            }
        }
    }

    private static void AssertUnboxedStandaloneDamage(string id, System.Text.Json.JsonElement probe, bool expectCritical)
    {
        var nodes = probe.GetProperty("damageNodes").EnumerateArray().ToArray();
        var node = Assert.Single(nodes);
        var text = node.GetProperty("text").GetString()!;
        Assert.Matches(@"^-\d+$", text);
        Assert.Equal("rgba(0, 0, 0, 0)", node.GetProperty("backgroundColor").GetString());
        Assert.Equal(0d, node.GetProperty("borderTopWidth").GetDouble());
        Assert.Equal(0d, node.GetProperty("borderRightWidth").GetDouble());
        Assert.Equal(0d, node.GetProperty("borderBottomWidth").GetDouble());
        Assert.Equal(0d, node.GetProperty("borderLeftWidth").GetDouble());
        Assert.Empty(node.GetProperty("overlaps").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(node.GetProperty("ariaLabel").GetString()), $"{id}: missing accessible damage label");
        if (expectCritical)
        {
            Assert.Contains("crit-damage", node.GetProperty("cls").GetString());
            Assert.True(node.GetProperty("fontSizePx").GetDouble() > 14.0, $"{id}: critical damage must be visually distinct");
        }
    }

    private static async Task SeedNearDefeatAsync(SqliteGameplayStore store)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={store.StoragePath};Pooling=False");
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE gameplay_run_state SET player_current_hp = 1 WHERE id = 1;";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task SeedEnduranceWaveAsync(SqliteGameplayStore store)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={store.StoragePath};Pooling=False");
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE gameplay_run_state SET sector = 64, opponent_current_hp = @hp WHERE id = 1;";
        command.Parameters.AddWithValue("@hp", CyberDefenseScalingPolicy.GetNormalMaxHp(64));
        await command.ExecuteNonQueryAsync();
    }

    private static async Task SeedCriticalAsync(SqliteGameplayStore store)
    {
        await store.PurchaseCriticalStrikeUpgradeAsync(0, 0);
        await SeedEnduranceWaveAsync(store);
        for (int i = 0; i < CyberDefenseCriticalStrikePolicy.GetTriggerInterval(1) - 1; i++)
        {
            var intent = new CyberDefensePendingIntentRecord($"crit-seed-{i}", "1+1", true, true, 1000, 0, DateTimeOffset.UnixEpoch,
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

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        using var limit = new CancellationTokenSource(Timeout);
        while (!await condition())
            await Task.Delay(1, limit.Token);
    }

    private sealed record PendingDelay(TimeSpan Duration, TaskCompletionSource Gate)
    {
        public void Release() => Gate.TrySetResult();
    }

    private sealed class ControlledDelayClock
    {
        private readonly Channel<PendingDelay> _channel = Channel.CreateUnbounded<PendingDelay>();

        public Task Delay(TimeSpan duration, CancellationToken ct)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _channel.Writer.TryWrite(new PendingDelay(duration, gate));
            ct.Register(() => gate.TrySetCanceled(ct));
            return gate.Task.WaitAsync(ct);
        }

        public async Task<PendingDelay> NextAsync()
        {
            while (true)
            {
                var next = await _channel.Reader.ReadAsync().AsTask().WaitAsync(Timeout);
                if (!next.Gate.Task.IsCompleted) return next;
            }
        }
    }

    private sealed class RecordingSoundDriver : ICyberDefenseSoundDriver
    {
        public List<CyberDefenseSoundCue> Cues { get; } = [];
        public IDisposable Start(CyberDefenseSoundCue cue)
        {
            Cues.Add(cue);
            return new NoOpLease();
        }

        private sealed class NoOpLease : IDisposable
        {
            public void Dispose() { }
        }
    }
}
