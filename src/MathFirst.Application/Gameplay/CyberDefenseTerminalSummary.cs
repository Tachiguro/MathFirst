namespace MathFirst.Application.Gameplay;

using MathFirst.Application.Persistence;
using MathFirst.Application.Practice;
using MathFirst.Domain.CyberDefense;

public enum CyberDefenseTerminalSummaryScope
{
    Run = 1,
    Session = 2
}

/// <summary>
/// Truthful terminal result summary for System Overload (Game Over).
/// Explicitly distinguishes validated committed-receipt run totals (<see cref="CyberDefenseTerminalSummaryScope.Run"/>)
/// from in-memory current-session practice totals (<see cref="CyberDefenseTerminalSummaryScope.Session"/>).
/// </summary>
public sealed record CyberDefenseTerminalSummary(
    string TerminalSubmissionId,
    long ResetEpoch,
    CyberDefenseTerminalSummaryScope Scope,
    int ReachedSector,
    int CompletedTasks,
    int CorrectAnswers,
    long? ActiveAnsweringTimeMs,
    long? MedianCorrectLatencyMs)
{
    public bool HasValidCounts =>
        !string.IsNullOrWhiteSpace(TerminalSubmissionId) &&
        ReachedSector >= 1 &&
        CompletedTasks > 0 &&
        CorrectAnswers >= 0 &&
        CorrectAnswers <= CompletedTasks &&
        (ActiveAnsweringTimeMs is null or >= 0) &&
        (MedianCorrectLatencyMs is null or > 0) &&
        (Scope == CyberDefenseTerminalSummaryScope.Run
            ? ActiveAnsweringTimeMs.HasValue && !MedianCorrectLatencyMs.HasValue
            : !ActiveAnsweringTimeMs.HasValue);

    public int? MistakeCount => HasValidCounts ? CompletedTasks - CorrectAnswers : null;

    public decimal AccuracyPercentage => CompletedTasks > 0 ? 100m * CorrectAnswers / CompletedTasks : 0m;

    public string ScopeAttribute => Scope == CyberDefenseTerminalSummaryScope.Run ? "run" : "session";

    /// <summary>
    /// Builds a clearly session-scoped terminal summary from the authoritative current session totals
    /// combined with the terminal receipt's reached sector when complete epoch receipt history is unavailable.
    /// Never fabricates run totals or zero-task summaries.
    /// </summary>
    public static CyberDefenseTerminalSummary? FromSessionSummary(
        CyberDefenseReceiptRecord receipt,
        PracticeSessionSummary sessionSummary)
    {
        if (receipt.ReceiptKind != CyberDefenseReceiptKind.Applied ||
            receipt.TransitionResult is not { IsGameOver: true, TerminalSnapshot: { Sector: >= 1 } terminal })
        {
            return null;
        }

        if (sessionSummary.CompletedCount <= 0 ||
            sessionSummary.CorrectCount < 0 ||
            sessionSummary.CorrectCount > sessionSummary.CompletedCount)
        {
            return null;
        }

        long? median = sessionSummary.MedianCorrectLatencyMs is > 0
            ? sessionSummary.MedianCorrectLatencyMs
            : null;

        var summary = new CyberDefenseTerminalSummary(
            TerminalSubmissionId: receipt.SubmissionId,
            ResetEpoch: receipt.ResetEpoch,
            Scope: CyberDefenseTerminalSummaryScope.Session,
            ReachedSector: terminal.Sector,
            CompletedTasks: sessionSummary.CompletedCount,
            CorrectAnswers: sessionSummary.CorrectCount,
            ActiveAnsweringTimeMs: null,
            MedianCorrectLatencyMs: median);

        return summary.HasValidCounts ? summary : null;
    }

    /// <summary>
    /// Derives exact run-scoped totals from validated committed combat receipts since the start of the epoch
    /// or the most recent prior Game Over, up to and including <paramref name="terminalSubmissionId"/>.
    /// Calm Mode receipts are excluded; missing, legacy, or inconsistent receipt chains fail closed to <c>null</c>.
    /// </summary>
    public static CyberDefenseTerminalSummary? FromReceipts(
        IReadOnlyList<CyberDefenseReceiptRecord> receipts,
        string terminalSubmissionId,
        long resetEpoch)
    {
        var applied = receipts.Where(r => r.ReceiptKind == CyberDefenseReceiptKind.Applied).ToArray();
        if (applied.Any(r => r.ResetEpoch != resetEpoch || !r.IsEligible || r.ResponseLatencyMs <= 0 || r.AwardedXp is null or <= 0 ||
            r.CumulativeXpAfter is null || r.PlayerLevelAfter is null || r.TransitionResult is null))
        {
            return null;
        }

        var ordered = applied.OrderBy(r => r.CumulativeXpAfter!.Value).ToArray();
        if (ordered.Select(r => r.SubmissionId).Distinct(StringComparer.Ordinal).Count() != ordered.Length)
        {
            return null;
        }

        try
        {
            long previousXp = 0, runActiveTime = 0;
            int sector = 1, runAnswers = 0, runCorrect = 0;
            foreach (var receipt in ordered)
            {
                var transition = receipt.TransitionResult!;
                if (checked(previousXp + receipt.AwardedXp!.Value) != receipt.CumulativeXpAfter ||
                    CyberDefenseLevelPolicy.GetLevel(receipt.CumulativeXpAfter!.Value) != receipt.PlayerLevelAfter)
                {
                    return null;
                }

                var expectedNextSector = transition.IsGameOver ? 1 : transition.IsSectorCompleted ? checked(sector + 1) : sector;
                if (transition.NextState.Sector != expectedNextSector ||
                    (transition.IsGameOver && transition.TerminalSnapshot?.Sector != sector))
                {
                    return null;
                }

                runAnswers = checked(runAnswers + 1);
                if (receipt.IsCorrect)
                {
                    runCorrect = checked(runCorrect + 1);
                }

                runActiveTime = checked(runActiveTime + receipt.ResponseLatencyMs);
                previousXp = receipt.CumulativeXpAfter.Value;

                if (receipt.SubmissionId == terminalSubmissionId)
                {
                    return transition.IsGameOver
                        ? new CyberDefenseTerminalSummary(
                            TerminalSubmissionId: terminalSubmissionId,
                            ResetEpoch: resetEpoch,
                            Scope: CyberDefenseTerminalSummaryScope.Run,
                            ReachedSector: sector,
                            CompletedTasks: runAnswers,
                            CorrectAnswers: runCorrect,
                            ActiveAnsweringTimeMs: runActiveTime,
                            MedianCorrectLatencyMs: null)
                        : null;
                }

                sector = expectedNextSector;
                if (transition.IsGameOver)
                {
                    runAnswers = 0;
                    runCorrect = 0;
                    runActiveTime = 0;
                }
            }
        }
        catch (OverflowException)
        {
            return null;
        }

        return null;
    }
}
