using Xunit;

namespace MatchReporting;

public sealed class ReportPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private readonly ReportPolicy _policy = new(Window);

    [Theory]
    [InlineData(true, NextAction.AskOpponent)]
    [InlineData(false, NextAction.SubmitToBracket)]
    public void First_submission_follows_tournament_rules(bool confirm, NextAction expected)
    {
        Assert.Equal(expected, _policy.Decide(new MatchState(confirm), Start));
    }

    [Fact]
    public void A_second_submission_cannot_replace_a_pending_score()
    {
        var match = new MatchState(RequiresConfirmation: true, HasPendingReport: true);
        Assert.Equal(NextAction.KeepPendingReport, _policy.Decide(match, Start));
    }

    [Theory]
    [InlineData(0, NextAction.RejectRepeat)]
    [InlineData(299, NextAction.RejectRepeat)]
    [InlineData(300, NextAction.RejectRepeat)]
    [InlineData(301, NextAction.SubmitToBracket)]
    public void A_successful_write_blocks_retries_through_the_boundary(int seconds, NextAction expected)
    {
        var match = new MatchState(RequiresConfirmation: false, LastSuccessfulWrite: Start);
        Assert.Equal(expected, _policy.Decide(match, Start.AddSeconds(seconds)));
    }

    [Fact]
    public void A_later_attempt_still_needs_confirmation_if_the_rules_require_it()
    {
        var match = new MatchState(RequiresConfirmation: true, LastSuccessfulWrite: Start);
        Assert.Equal(NextAction.AskOpponent, _policy.Decide(match, Start.AddHours(3)));
    }

    [Fact]
    public void A_failed_attempt_can_be_retried_after_a_reset()
    {
        var reopened = new MatchState(RequiresConfirmation: false, LastSuccessfulWrite: Start);
        var later = Start.AddHours(3);
        Assert.Equal(NextAction.SubmitToBracket, _policy.Decide(reopened, later));

        // The provider refused the first attempt. Only a success changes the timestamp.
        Assert.Equal(NextAction.SubmitToBracket, _policy.Decide(reopened, later.AddSeconds(1)));
        var accepted = reopened with { LastSuccessfulWrite = later.AddSeconds(1) };
        Assert.Equal(NextAction.RejectRepeat, _policy.Decide(accepted, later.AddSeconds(2)));
    }

    [Fact]
    public void A_guard_window_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReportPolicy(TimeSpan.Zero));
    }
}
