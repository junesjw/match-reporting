namespace MatchReporting;

public enum NextAction
{
    KeepPendingReport,
    RejectRepeat,
    AskOpponent,
    SubmitToBracket
}

public readonly record struct MatchState(
    bool RequiresConfirmation,
    bool HasPendingReport = false,
    DateTimeOffset? LastSuccessfulWrite = null);

public sealed class ReportPolicy
{
    private readonly TimeSpan _window;

    public ReportPolicy(TimeSpan window)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        _window = window;
    }

    public NextAction Decide(MatchState match, DateTimeOffset now)
    {
        if (match.HasPendingReport)
            return NextAction.KeepPendingReport;

        if (match.LastSuccessfulWrite is { } last && now - last <= _window)
            return NextAction.RejectRepeat;

        return match.RequiresConfirmation
            ? NextAction.AskOpponent
            : NextAction.SubmitToBracket;
    }
}
