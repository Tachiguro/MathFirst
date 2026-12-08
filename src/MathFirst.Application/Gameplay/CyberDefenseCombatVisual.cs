namespace MathFirst.Application.Gameplay;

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
    string? DefeatedScaleClass)
{
    public bool IsDefeat => DefeatedAssetPath is not null;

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

    public bool FitsScene(CyberDefenseHudViewModel model) =>
        TargetSector == model.SectorNumber && TargetOpponentIndex + (IsDefeat ? 1 : 0) == model.OpponentIndex;

    public static CyberDefenseCombatVisual? FromConsumption(CyberDefenseConsumptionResult? result, long revision)
    {
        if (result is not { Status: CyberDefenseConsumptionStatus.Success, Receipt: { ReceiptKind: CyberDefenseReceiptKind.Applied } receipt } ||
            receipt.TransitionResult is not { IsGameOver: false } transition)
        {
            return null;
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
