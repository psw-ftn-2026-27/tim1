using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;
using Xunit;

namespace Payment.Tests.Unit.Requests;

public class WalletRequestRiskAssessorTests
{
    private readonly WalletRequestRiskAssessor _assessor = new();

    private static RequestDecision CreateDecision() =>
        RequestDecision.ByAdministrator(RiskLevel.Unknown, new RiskAssessment([]));

    private static TopUpRequest ApprovedTopUp(Wallet wallet, decimal amount)
    {
        var request = new TopUpRequest(wallet.Id, amount);
        request.Approve(CreateDecision());
        return request;
    }

    private static RiskSignal SignalOf(RiskAssessment assessment, RiskSignalKind kind) =>
        assessment.Signals.Single(signal => signal.Kind == kind);

    [Fact]
    public void Withdrawal_covered_by_earnings_from_sales_does_not_raise_the_risk()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.ReceivePayment(new ProductReference(ProductType.Tour, Guid.NewGuid()), "A tour", 1000m);
        var withdrawal = new WithdrawalRequest(wallet.Id, 800m);

        var assessment = _assessor.Assess(withdrawal, wallet, [], [withdrawal]);

        SignalOf(assessment, RiskSignalKind.WithdrawalsAgainstTopUps).Contribution.Should().Be(0m);
        SignalOf(assessment, RiskSignalKind.UnspentTopUps).SkippedBecause.Should().NotBeNull();
    }

    [Fact]
    public void User_with_two_pending_requests_and_no_history_has_unknown_risk()
    {
        var wallet = new Wallet(Guid.NewGuid());
        var first = new TopUpRequest(wallet.Id, 500m);
        var second = new TopUpRequest(wallet.Id, 700m);

        var assessment = _assessor.Assess(first, wallet, [first, second], []);

        assessment.Level.Should().Be(RiskLevel.Unknown);
    }

    [Fact]
    public void Request_counts_once_in_the_amount_signal_whether_or_not_the_list_holds_it()
    {
        var wallet = new Wallet(Guid.NewGuid());
        var approved = ApprovedTopUp(wallet, 100m);
        var request = new TopUpRequest(wallet.Id, 300m);

        var saved = _assessor.Assess(request, wallet, [approved, request], []);
        var notSaved = _assessor.Assess(request, wallet, [approved], []);

        SignalOf(notSaved, RiskSignalKind.PendingAmount).Value.Should().Be(3m);
        SignalOf(saved, RiskSignalKind.PendingAmount).Value.Should().Be(3m);
    }

    [Fact]
    public void Request_being_assessed_is_not_counted_as_a_resolved_request()
    {
        var wallet = new Wallet(Guid.NewGuid());
        var request = new WithdrawalRequest(wallet.Id, 300m);

        var assessment = _assessor.Assess(request, wallet, [], []);

        SignalOf(assessment, RiskSignalKind.RejectedRequests).SkippedBecause.Should().Be(SkipReason.NoResolvedRequests);
    }

    [Fact]
    public void More_pending_requests_of_the_same_kind_raise_the_amount_signal()
    {
        var wallet = new Wallet(Guid.NewGuid());
        var approved = ApprovedTopUp(wallet, 100m);
        var request = new TopUpRequest(wallet.Id, 200m);
        var another = new TopUpRequest(wallet.Id, 200m);

        var alone = _assessor.Assess(request, wallet, [approved, request], []);
        var withAnother = _assessor.Assess(request, wallet, [approved, request, another], []);

        SignalOf(withAnother, RiskSignalKind.PendingAmount).Contribution
            .Should().BeGreaterThan(SignalOf(alone, RiskSignalKind.PendingAmount).Contribution!.Value);
    }

    [Fact]
    public void Author_with_earnings_and_no_resolved_request_is_assessed_by_the_remaining_signals()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.ReceivePayment(new ProductReference(ProductType.Tour, Guid.NewGuid()), "A tour", 1000m);
        var withdrawal = new WithdrawalRequest(wallet.Id, 500m);

        var assessment = _assessor.Assess(withdrawal, wallet, [], [withdrawal]);

        assessment.Level.Should().NotBe(RiskLevel.Unknown);
        SignalOf(assessment, RiskSignalKind.RejectedRequests).SkippedBecause.Should().Be(SkipReason.NoResolvedRequests);
    }

    [Fact]
    public void Withdrawal_of_topped_up_money_without_purchases_raises_the_risk()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Deposit(1000m);
        wallet.ReserveForWithdrawal(1000m);
        var withdrawal = new WithdrawalRequest(wallet.Id, 1000m);

        var assessment = _assessor.Assess(withdrawal, wallet, [], [withdrawal]);

        SignalOf(assessment, RiskSignalKind.UnspentTopUps).Contribution.Should().Be(1m);
    }

    [Fact]
    public void Subscription_payment_counts_as_spent_money()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Deposit(1000m);
        wallet.PayForSubscription(400m);
        var withdrawal = new WithdrawalRequest(wallet.Id, 600m);

        var assessment = _assessor.Assess(withdrawal, wallet, [], [withdrawal]);

        SignalOf(assessment, RiskSignalKind.UnspentTopUps).Contribution.Should().Be(0.6m);
    }

    [Fact]
    public void Spending_signal_is_skipped_for_a_top_up()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Deposit(1000m);
        var request = new TopUpRequest(wallet.Id, 500m);

        var assessment = _assessor.Assess(request, wallet, [request], []);

        SignalOf(assessment, RiskSignalKind.UnspentTopUps).IsSkipped.Should().BeTrue();
    }
}
