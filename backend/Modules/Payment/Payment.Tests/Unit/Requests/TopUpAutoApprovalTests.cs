using FluentAssertions;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class TopUpAutoApprovalTests
{
    private readonly TopUpAutoApproval _autoApproval = new();

    private static RiskAssessment AssessmentOf(RiskLevel level)
    {
        return level switch
        {
            RiskLevel.Low => new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, 0m, 0m, null)]),
            RiskLevel.Medium => new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, 0.4m, 0.4m, null)]),
            RiskLevel.High => new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, 0.8m, 0.8m, null)]),
            _ => new RiskAssessment([])
        };
    }

    // A wallet whose first transaction is a week old at the returned time.
    private static (Wallet Wallet, DateTime Now) WalletWithAWeekOfHistory()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Deposit(50m);

        return (wallet, wallet.Transactions[0].OccurredAt.AddDays(7));
    }

    private static TopUpRequest ApprovedByAdministrator(Wallet wallet)
    {
        var request = new TopUpRequest(wallet.Id, 10m);
        request.Approve(RequestDecision.ByAdministrator(RiskLevel.Low, AssessmentOf(RiskLevel.Low)));
        return request;
    }

    private static TopUpRequest ApprovedBySystem(Wallet wallet, decimal amount, DateTime decidedAt)
    {
        var request = new TopUpRequest(wallet.Id, amount);
        request.Approve(RequestDecision.BySystem(AssessmentOf(RiskLevel.Low), decidedAt));
        return request;
    }

    private static List<TopUpRequest> ThreeApprovedByAdministrator(Wallet wallet) =>
        [ApprovedByAdministrator(wallet), ApprovedByAdministrator(wallet), ApprovedByAdministrator(wallet)];

    [Fact]
    public void Top_up_that_meets_every_condition_is_approved()
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 50m);

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, ThreeApprovedByAdministrator(wallet), now);

        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(RiskLevel.Medium)]
    [InlineData(RiskLevel.High)]
    [InlineData(RiskLevel.Unknown)]
    public void Top_up_waits_when_the_risk_is_not_low(RiskLevel level)
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 50m);

        var result = _autoApproval.CanApprove(request, AssessmentOf(level), wallet, ThreeApprovedByAdministrator(wallet), now);

        result.Should().BeFalse();
    }

    [Fact]
    public void Top_up_waits_with_two_approved_by_an_administrator_and_one_rejected()
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 50m);
        var rejected = new TopUpRequest(wallet.Id, 10m);
        rejected.Reject("Not paid.", RequestDecision.ByAdministrator(RiskLevel.Low, AssessmentOf(RiskLevel.Low)));
        var earlier = new List<TopUpRequest> { ApprovedByAdministrator(wallet), ApprovedByAdministrator(wallet), rejected };

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, earlier, now);

        result.Should().BeFalse();
    }

    [Fact]
    public void Top_ups_approved_by_the_system_do_not_count_among_the_three_of_an_administrator()
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 10m);
        var earlier = new List<TopUpRequest>
        {
            ApprovedByAdministrator(wallet),
            ApprovedByAdministrator(wallet),
            ApprovedBySystem(wallet, 5m, now.AddDays(-3))
        };

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, earlier, now);

        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void Top_up_needs_seven_days_since_the_first_transaction(long ticksFromSevenDays, bool expected)
    {
        var (wallet, sevenDaysLater) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 50m);

        var result = _autoApproval.CanApprove(
            request, AssessmentOf(RiskLevel.Low), wallet, ThreeApprovedByAdministrator(wallet), sevenDaysLater.AddTicks(ticksFromSevenDays));

        result.Should().Be(expected);
    }

    [Fact]
    public void Top_up_of_a_wallet_without_a_transaction_waits()
    {
        var wallet = new Wallet(Guid.NewGuid());
        var request = new TopUpRequest(wallet.Id, 50m);

        var result = _autoApproval.CanApprove(
            request, AssessmentOf(RiskLevel.Low), wallet, ThreeApprovedByAdministrator(wallet), DateTime.UtcNow.AddYears(1));

        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(50.01, false)]
    public void Top_up_is_approved_only_when_the_sum_in_24_hours_does_not_pass_the_limit(double amount, bool expected)
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, (decimal)amount);
        var earlier = ThreeApprovedByAdministrator(wallet);
        earlier.Add(ApprovedBySystem(wallet, 50m, now.AddHours(-1)));

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, earlier, now);

        result.Should().Be(expected);
    }

    [Fact]
    public void Top_up_approved_by_the_system_more_than_24_hours_ago_is_not_in_the_sum()
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 100m);
        var earlier = ThreeApprovedByAdministrator(wallet);
        earlier.Add(ApprovedBySystem(wallet, 100m, now.AddHours(-24).AddMinutes(-1)));

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, earlier, now);

        result.Should().BeTrue();
    }

    [Fact]
    public void Top_up_approved_by_an_administrator_in_the_last_24_hours_is_not_in_the_sum()
    {
        var (wallet, now) = WalletWithAWeekOfHistory();
        var request = new TopUpRequest(wallet.Id, 100m);
        var earlier = ThreeApprovedByAdministrator(wallet);

        var result = _autoApproval.CanApprove(request, AssessmentOf(RiskLevel.Low), wallet, earlier, now);

        result.Should().BeTrue();
    }
}
