using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.WalletRequestReview;
using Payment.Application.Wallets;
using Payment.Domain.Requests;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.WalletRequestReview;

public class WalletRequestReviewQueryTests : BaseIntegrationTest
{
    public WalletRequestReviewQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Pending_requests_are_ordered_by_risk_with_the_larger_unknown_amount_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var pendingSeedCount =
            TopUpRequestSeed.All.Count(topUpRequest => topUpRequest.Status == WalletRequestStatus.Pending)
            + WithdrawalRequestSeed.All.Count(withdrawalRequest =>
                withdrawalRequest.Status == WalletRequestStatus.Pending);

        var requests = await client.GetFromJsonAsync<List<PendingRequestDto>>(
            "/api/payment/wallet/requests/pending", JsonOptions);

        requests.Should().HaveCount(pendingSeedCount);
        var order = requests!.Select(request => request.Risk.Level).ToList();
        order.Select(RankOf).Should().BeInAscendingOrder();
        IdsOf(requests, RiskLevel.High).Should().Contain(
            [TopUpRequestSeed.ExplorersPendingTopUp.Id, WithdrawalRequestSeed.SecondExplorersPendingWithdrawal.Id]);
        IdsOf(requests, RiskLevel.Unknown).Should().Equal(
            TopUpRequestSeed.UnknownLargePendingTopUp.Id, TopUpRequestSeed.UnknownSmallPendingTopUp.Id);
        // The second explorer's wallet was topped up just now, so the time signal is almost 1 and
        // the score of its pending top-up falls just under the high boundary.
        IdsOf(requests, RiskLevel.Medium).Should().BeEquivalentTo(
            [TopUpRequestSeed.MediumRiskPendingTopUp.Id, TopUpRequestSeed.SecondExplorersPendingTopUp.Id]);
        IdsOf(requests, RiskLevel.Low).Should().Equal(TopUpRequestSeed.LowRiskPendingTopUp.Id);
        requests.Single(request => request.Id == TopUpRequestSeed.ExplorersPendingTopUp.Id).Should().Match<PendingRequestDto>(
            request => request.Type == WalletRequestType.TopUp
                && request.SubmitterId == WellKnownUsers.Explorer
                && request.Amount == TopUpRequestSeed.ExplorersPendingTopUp.Amount);
        requests.Single(request => request.Id == TopUpRequestSeed.UnknownSmallPendingTopUp.Id)
            .Risk.MainReason.Should().Be("Korisnik nema istoriju");
    }

    [Fact]
    public async Task Decided_request_shows_the_stored_level_whatever_the_history_of_the_user_is_now()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var decided = await client.GetFromJsonAsync<PageResult<DecidedRequestDto>>(
            "/api/payment/wallet/requests/decided?page=1&pageSize=100", JsonOptions);

        decided!.Items.Should().Contain(request =>
            request.Id == TopUpRequestSeed.ExplorersRejectedTopUp.Id
            && request.Status == WalletRequestStatus.Rejected
            && request.RejectionReason == TopUpRequestSeed.ExplorersRejectedTopUp.RejectionReason
            && request.DecidedBy == DecisionMaker.Administrator
            && request.Risk!.Level == RiskLevel.Low);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_requests_to_review()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/wallet/requests/pending");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Customer_cannot_see_requests_to_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/payment/wallet/requests/decided");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static int RankOf(RiskLevel level)
    {
        return level switch
        {
            RiskLevel.High => 0,
            RiskLevel.Unknown => 1,
            RiskLevel.Medium => 2,
            _ => 3
        };
    }

    private static List<Guid> IdsOf(List<PendingRequestDto> requests, RiskLevel level)
    {
        return [.. requests.Where(request => request.Risk.Level == level).Select(request => request.Id)];
    }
}
