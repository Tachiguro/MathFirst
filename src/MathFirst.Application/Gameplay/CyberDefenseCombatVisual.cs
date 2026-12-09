namespace MathFirst.Application.Gameplay;

using System;
using MathFirst.Application.Persistence;
using MathFirst.Application.Practice;
using MathFirst.Domain.CyberDefense;

/// <summary>One decorative event from a newly applied receipt. This projection has no effect on gameplay.</summary>
public sealed record CyberDefenseCombatVisual(
    string SubmissionId,
    long ResetEpoch,
    long Revision,
    int TargetSector,
    int TargetOpponentIndex,
    CyberDefenseFeedbackKind AttackFeedback,
    int OpponentDamage,
    bool IsIncorrect,
    int AbsorbedDamage,
    int PlayerDamage,
    bool IsBossDefeat,
    string? DefeatedAssetPath,
    string? DefeatedScaleClass,
    CyberDefenseTerminalRunSnapshot? TerminalSnapshot = null)
{
    public bool IsDefeat => DefeatedAssetPath is not null;

    public bool IsGameOver => TerminalSnapshot is not null;

    /// <summary>
    /// Issue #152: boss-defeat and incoming defense/damage visuals complete visibly on the combat surface
    /// before any persistent recap, terminal restart, or educational feedback overlay covers the scene.
    /// </summary>
    public bool RequiresSequentialCompletion => IsBossDefeat || IsIncorrect;

    public string Kind => (IsBossDefeat, IsDefeat, AttackFeedback, AbsorbedDamage > 0, PlayerDamage > 0) switch
    {
        (true, _, _, _, _) => "boss-defeat",
        (_, true, _, _, _) => "defeat",
        (_, _, CyberDefenseFeedbackKind.CriticalHit, _, _) => "critical",
        (_, _, CyberDefenseFeedbackKind.Hit, _, _) => "hit",
        (_, _, _, true, true) => "shield-damage",
        (_, _, _, true, _) => "shield",
        (_, _, _, _, true) => "damage",
        _ => "miss"
    };

    public int DurationMs => Kind switch
    {
        "boss-defeat" => 820,
        "defeat" => 580,
        "critical" => 460,
        "hit" => 340,
        _ => 420
    };

    public int ParticleCount => Kind switch
    {
        "boss-defeat" => 12,
        "defeat" => 9,
        "critical" => 8,
        "hit" => 5,
        _ => 0
    };

    public bool FitsScene(CyberDefenseHudViewModel model)
    {
        if (TerminalSnapshot is not null)
        {
            return model.SectorNumber == 1 && model.OpponentIndex == 0;
        }

        if (IsBossDefeat)
        {
            return TargetSector + 1 == model.SectorNumber && model.OpponentIndex == 0;
        }

        return TargetSector == model.SectorNumber && TargetOpponentIndex + (IsDefeat ? 1 : 0) == model.OpponentIndex;
    }

    /// <summary>
    /// Projects the truthful combat-surface HUD frame while a sequenced boss-defeat or terminal-defeat visual is active,
    /// before the next sector's first wave or the rebooted Sector 1 replaces the scene behind the persistent summary card.
    /// </summary>
    public CyberDefenseHudViewModel ProjectSceneModel(CyberDefenseHudViewModel authoritativeModel)
    {
        ArgumentNullException.ThrowIfNull(authoritativeModel);
        if (!FitsScene(authoritativeModel))
        {
            return authoritativeModel;
        }

        if (IsBossDefeat)
        {
            int normalCount = CyberDefenseScalingPolicy.GetNormalOpponentCount(TargetSector);
            int totalCount = CyberDefenseScalingPolicy.GetTotalOpponentCount(TargetSector);
            int bossMaxHp = CyberDefenseScalingPolicy.GetOpponentMaxHp(TargetSector, TargetOpponentIndex);
            var (nameKey, descKey, assetPath) = CyberDefenseHudViewModel.GetOpponentProfile(TargetOpponentIndex, isBoss: true);
            string scaleClass = DefeatedScaleClass ?? CyberDefenseOpponentScalePolicy.GetScaleClass(
                TargetSector, TargetOpponentIndex, normalCount, isSectorBoss: true, isBoss: true);

            return new CyberDefenseHudViewModel(
                sectorNumber: TargetSector,
                opponentIndex: TargetOpponentIndex,
                normalOpponentCount: normalCount,
                totalOpponentCount: totalCount,
                opponentKind: OpponentKind.Boss,
                isBoss: true,
                isSectorBoss: true,
                opponentCurrentHp: 0,
                opponentMaxHp: bossMaxHp,
                opponentHpPercentage: 0,
                playerCurrentHp: authoritativeModel.PlayerCurrentHp,
                playerMaxHp: authoritativeModel.PlayerMaxHp,
                playerHpPercentage: authoritativeModel.PlayerHpPercentage,
                opponentNameKey: nameKey,
                opponentDescKey: descKey,
                opponentAssetPath: assetPath,
                opponentScaleClass: scaleClass,
                lastFeedback: AttackFeedback,
                lastAppliedOpponentDamage: OpponentDamage,
                lastAppliedPlayerDamage: authoritativeModel.LastAppliedPlayerDamage,
                lastAppliedHealing: authoritativeModel.LastAppliedHealing,
                isOpponentDefeated: true,
                isGameOver: false,
                feedbackRevision: authoritativeModel.FeedbackRevision,
                terminalSnapshot: null,
                shieldCapacity: authoritativeModel.ShieldCapacity,
                activeShields: authoritativeModel.ActiveShields,
                shieldRechargeUnits: authoritativeModel.ShieldRechargeUnits);
        }

        if (TerminalSnapshot is { } terminal)
        {
            int normalCount = CyberDefenseScalingPolicy.GetNormalOpponentCount(terminal.Sector);
            int totalCount = CyberDefenseScalingPolicy.GetTotalOpponentCount(terminal.Sector);
            bool isBoss = terminal.Kind == OpponentKind.Boss;
            int opponentHpPct = terminal.OpponentMaxHp > 0
                ? (int)Math.Round((double)Math.Clamp(terminal.OpponentCurrentHp, 0, terminal.OpponentMaxHp) / terminal.OpponentMaxHp * 100)
                : 0;
            var (nameKey, descKey, assetPath) = CyberDefenseHudViewModel.GetOpponentProfile(terminal.OpponentIndex, isBoss);
            string scaleClass = CyberDefenseOpponentScalePolicy.GetScaleClass(
                terminal.Sector, terminal.OpponentIndex, normalCount, isSectorBoss: isBoss, isBoss: isBoss);

            return new CyberDefenseHudViewModel(
                sectorNumber: terminal.Sector,
                opponentIndex: terminal.OpponentIndex,
                normalOpponentCount: normalCount,
                totalOpponentCount: totalCount,
                opponentKind: terminal.Kind,
                isBoss: isBoss,
                isSectorBoss: isBoss,
                opponentCurrentHp: terminal.OpponentCurrentHp,
                opponentMaxHp: terminal.OpponentMaxHp,
                opponentHpPercentage: opponentHpPct,
                playerCurrentHp: 0,
                playerMaxHp: authoritativeModel.PlayerMaxHp,
                playerHpPercentage: 0,
                opponentNameKey: nameKey,
                opponentDescKey: descKey,
                opponentAssetPath: assetPath,
                opponentScaleClass: scaleClass,
                lastFeedback: CyberDefenseFeedbackKind.None,
                lastAppliedOpponentDamage: 0,
                lastAppliedPlayerDamage: PlayerDamage,
                lastAppliedHealing: 0,
                isOpponentDefeated: false,
                isGameOver: true,
                feedbackRevision: authoritativeModel.FeedbackRevision,
                terminalSnapshot: terminal,
                shieldCapacity: authoritativeModel.ShieldCapacity,
                activeShields: 0,
                shieldRechargeUnits: 0);
        }

        return authoritativeModel;
    }

    public static CyberDefenseCombatVisual? FromConsumption(CyberDefenseConsumptionResult? result, long revision)
    {
        if (result is not { Status: CyberDefenseConsumptionStatus.Success, Receipt: { ReceiptKind: CyberDefenseReceiptKind.Applied } receipt } ||
            receipt.TransitionResult is not { } transition)
        {
            return null;
        }

        if (transition.IsGameOver)
        {
            if (transition.TerminalSnapshot is not { } terminal)
            {
                return null;
            }

            return new(
                receipt.SubmissionId,
                receipt.ResetEpoch,
                revision,
                terminal.Sector,
                terminal.OpponentIndex,
                CyberDefenseFeedbackKind.None,
                OpponentDamage: 0,
                IsIncorrect: true,
                AbsorbedDamage: transition.AbsorbedEnemyDamage,
                PlayerDamage: transition.AppliedPlayerDamage,
                IsBossDefeat: false,
                DefeatedAssetPath: null,
                DefeatedScaleClass: null,
                TerminalSnapshot: terminal);
        }

        var attack = CyberDefenseFeedbackKind.None;
        if (transition.AppliedOpponentDamage > 0)
        {
            attack = receipt.CriticalBonusPercent is > 0 ? CyberDefenseFeedbackKind.CriticalHit : CyberDefenseFeedbackKind.Hit;
        }

        // A normal defeat advances exactly one wave. Sector completion advances to the first wave of the next
        // sector. Use those receipt coordinates to recover the pre-transition target independently of the live HUD.
        int sector = transition.NextState.Sector;
        int index = transition.NextState.OpponentIndex;
        string? assetPath = null;
        string? scaleClass = null;
        if (transition.IsOpponentDefeated)
        {
            bool boss = transition.IsSectorCompleted;
            sector = boss ? sector - 1 : sector;
            index = boss ? CyberDefenseScalingPolicy.GetBossIndex(sector) : index - 1;
            assetPath = CyberDefenseHudViewModel.GetOpponentProfile(index, boss).AssetPath;
            scaleClass = CyberDefenseOpponentScalePolicy.GetScaleClass(sector, index,
                CyberDefenseScalingPolicy.GetNormalOpponentCount(sector), isSectorBoss: boss, isBoss: boss);
        }

        return new(receipt.SubmissionId, receipt.ResetEpoch, revision, sector, index, attack,
            transition.AppliedOpponentDamage, !transition.IsCorrect, transition.AbsorbedEnemyDamage,
            transition.AppliedPlayerDamage, transition.IsSectorCompleted, assetPath, scaleClass);
    }
}
