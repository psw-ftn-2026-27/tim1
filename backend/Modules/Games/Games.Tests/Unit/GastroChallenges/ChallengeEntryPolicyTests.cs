using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class ChallengeEntryPolicyTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    private readonly ChallengeEntryPolicy _policy = new();

    [Fact]
    public void Free_account_cannot_enter_a_second_ongoing_challenge()
    {
        var ongoing = ChallengeEndingAt(Now.AddDays(1));

        var isAllowed = _policy.AllowsEntry([ongoing], isPremium: false, Now);

        isAllowed.Should().BeFalse();
    }

    [Fact]
    public void Ended_challenges_do_not_count_towards_the_limit_of_a_free_account()
    {
        var ended = ChallengeEndingAt(Now);

        var isAllowed = _policy.AllowsEntry([ended], isPremium: false, Now);

        isAllowed.Should().BeTrue();
    }

    [Fact]
    public void Premium_account_can_enter_several_ongoing_challenges()
    {
        var first = ChallengeEndingAt(Now.AddDays(1));
        var second = ChallengeEndingAt(Now.AddDays(2));

        var isAllowed = _policy.AllowsEntry([first, second], isPremium: true, Now);

        isAllowed.Should().BeTrue();
    }

    private static GastroChallenge ChallengeEndingAt(DateTime end)
    {
        return new GastroChallenge("Najbolji burek", "Burek", "Novi Sad",
            new ChallengeArea(new Location(45.2551, 19.8451), 3000), new ChallengePeriod(Now.AddDays(-7), end));
    }
}
