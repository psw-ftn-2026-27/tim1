using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Infrastructure.Persistence;
using Payment.Application.WalletRequestReview;
using Payment.Domain.Requests;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.WalletRequestReview;

public class WalletRequestReviewCommandTests : BaseIntegrationTest
{
    public WalletRequestReviewCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_approves_a_top_up_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var expectedAvailableBalance =
            WalletSeed.ExplorersWallet.AvailableBalance + TopUpRequestSeed.ExplorersPendingTopUp.Amount;

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/top-ups/{TopUpRequestSeed.ExplorersPendingTopUp.Id}/approve",
            new DecideRequestDto(RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.TopUpRequests
            .Single(topUpRequest => topUpRequest.Id == TopUpRequestSeed.ExplorersPendingTopUp.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Approved);
        storedRequest.Decision!.DecidedBy.Should().Be(DecisionMaker.Administrator);
        storedRequest.Decision.Assessment.Level.Should().Be(RiskLevel.High);
        storedRequest.Decision.Assessment.Signals.Should().Contain(signal =>
            signal.Kind == RiskSignalKind.RejectedRequests && signal.Value == 1m);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(expectedAvailableBalance);
        storedWallet.ReservedBalance.Should().Be(WalletSeed.ExplorersWallet.ReservedBalance);
        storedWallet.Transactions.Should().ContainSingle(transaction =>
            transaction.Type == TransactionType.TopUp
            && transaction.Amount == TopUpRequestSeed.ExplorersPendingTopUp.Amount
            && transaction.BalanceAfter == expectedAvailableBalance);
    }

    [Fact]
    public async Task Administrator_rejects_a_top_up_request_with_a_reason()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var rejection = new RejectRequestDto("The payment proof is missing.", RiskLevel.High);

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/top-ups/{TopUpRequestSeed.ExplorersPendingTopUp.Id}/reject", rejection);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.TopUpRequests
            .Single(topUpRequest => topUpRequest.Id == TopUpRequestSeed.ExplorersPendingTopUp.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Rejected);
        storedRequest.RejectionReason.Should().Be(rejection.Reason);
        storedRequest.Decision!.DecidedBy.Should().Be(DecisionMaker.Administrator);
        storedRequest.Decision.Assessment.Level.Should().Be(RiskLevel.High);
        storedRequest.Decision.Assessment.Signals.Should().Contain(signal =>
            signal.Kind == RiskSignalKind.RejectedRequests && signal.Value == 1m);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(WalletSeed.ExplorersWallet.AvailableBalance);
        storedWallet.ReservedBalance.Should().Be(WalletSeed.ExplorersWallet.ReservedBalance);
        storedWallet.Transactions.Should().BeEmpty();
    }

    [Fact]
    public async Task Administrator_approves_a_withdrawal_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var paidOutAmount = WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Amount;

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/withdrawals/{WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Id}/approve",
            new DecideRequestDto(RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.WithdrawalRequests
            .Single(withdrawalRequest =>
                withdrawalRequest.Id == WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Approved);
        storedRequest.Decision!.DecidedBy.Should().Be(DecisionMaker.Administrator);
        storedRequest.Decision.Assessment.Level.Should().Be(RiskLevel.High);
        storedRequest.Decision.Assessment.Signals.Should().Contain(signal =>
            signal.Kind == RiskSignalKind.UnspentTopUps && signal.Value == 1m);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.SecondExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(WalletSeed.SecondExplorersWallet.AvailableBalance);
        storedWallet.ReservedBalance.Should().Be(WalletSeed.SecondExplorersWallet.ReservedBalance - paidOutAmount);
        storedWallet.Transactions.Should().ContainSingle(transaction =>
            transaction.Type == TransactionType.Payout
            && transaction.Amount == paidOutAmount
            && transaction.BalanceAfter == WalletSeed.SecondExplorersWallet.AvailableBalance);
    }

    [Fact]
    public async Task Administrator_rejects_a_withdrawal_request_with_a_reason()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var rejection = new RejectRequestDto("The bank account could not be verified.", RiskLevel.High);
        var returnedAmount = WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Amount;
        var expectedAvailableBalance = WalletSeed.SecondExplorersWallet.AvailableBalance + returnedAmount;

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/withdrawals/{WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Id}/reject",
            rejection);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.WithdrawalRequests
            .Single(withdrawalRequest =>
                withdrawalRequest.Id == WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Rejected);
        storedRequest.RejectionReason.Should().Be(rejection.Reason);
        storedRequest.Decision!.DecidedBy.Should().Be(DecisionMaker.Administrator);
        storedRequest.Decision.Assessment.Level.Should().Be(RiskLevel.High);
        storedRequest.Decision.Assessment.Signals.Should().Contain(signal =>
            signal.Kind == RiskSignalKind.UnspentTopUps && signal.Value == 1m);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.SecondExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(expectedAvailableBalance);
        storedWallet.ReservedBalance.Should().Be(WalletSeed.SecondExplorersWallet.ReservedBalance - returnedAmount);
        storedWallet.Transactions.Should().ContainSingle(transaction =>
            transaction.Type == TransactionType.ReservationReturn
            && transaction.Amount == returnedAmount
            && transaction.BalanceAfter == expectedAvailableBalance);
    }

    [Fact]
    public async Task Request_that_has_been_decided_cannot_be_decided_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/top-ups/{TopUpRequestSeed.ExplorersRejectedTopUp.Id}/approve",
            new DecideRequestDto(RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.TopUpRequests
            .Single(topUpRequest => topUpRequest.Id == TopUpRequestSeed.ExplorersRejectedTopUp.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Rejected);
        storedRequest.RejectionReason.Should().Be(TopUpRequestSeed.ExplorersRejectedTopUp.RejectionReason);
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(WalletSeed.ExplorersWallet.AvailableBalance);
        storedWallet.Transactions.Should().BeEmpty();
    }

    [Fact]
    public async Task Decision_on_a_request_that_does_not_exist_is_not_possible()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var approvedCountBefore = arrangeContext.TopUpRequests
            .Count(topUpRequest => topUpRequest.Status == WalletRequestStatus.Approved);

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/top-ups/{Guid.NewGuid()}/approve", new DecideRequestDto(RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.TopUpRequests
            .Count(topUpRequest => topUpRequest.Status == WalletRequestStatus.Approved)
            .Should().Be(approvedCountBefore);
    }

    [Fact]
    public async Task Request_is_not_decided_when_its_risk_level_changed_since_it_was_shown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeContext.Notifications
            .Count(notification => notification.RecipientId == WellKnownUsers.Explorer);

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/top-ups/{TopUpRequestSeed.ExplorersPendingTopUp.Id}/approve",
            new DecideRequestDto(RiskLevel.Low));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var storedRequest = assertContext.TopUpRequests
            .Single(topUpRequest => topUpRequest.Id == TopUpRequestSeed.ExplorersPendingTopUp.Id);
        storedRequest.Status.Should().Be(WalletRequestStatus.Pending);
        storedRequest.Decision.Should().BeNull();
        var storedWallet = assertContext.Wallets.Single(wallet => wallet.Id == WalletSeed.ExplorersWallet.Id);
        storedWallet.AvailableBalance.Should().Be(WalletSeed.ExplorersWallet.AvailableBalance);
        storedWallet.Transactions.Should().BeEmpty();
        using var assertNotificationsContext = Factory.CreateContext<NotificationsDbContext>();
        assertNotificationsContext.Notifications
            .Count(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .Should().Be(notificationCountBefore);
    }

    [Theory]
    [InlineData("top-ups", "approve")]
    [InlineData("top-ups", "reject")]
    [InlineData("withdrawals", "approve")]
    [InlineData("withdrawals", "reject")]
    public async Task Anonymous_user_cannot_decide_on_a_request(string kind, string decision)
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/{kind}/{Guid.NewGuid()}/{decision}", new RejectRequestDto("Reason", RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("top-ups", "approve")]
    [InlineData("top-ups", "reject")]
    [InlineData("withdrawals", "approve")]
    [InlineData("withdrawals", "reject")]
    public async Task Customer_cannot_decide_on_a_request(string kind, string decision)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(
            $"/api/payment/wallet/requests/{kind}/{Guid.NewGuid()}/{decision}", new RejectRequestDto("Reason", RiskLevel.High));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
