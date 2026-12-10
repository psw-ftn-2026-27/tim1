using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Products;
using Payment.Application.Promotions;
using Payment.Domain.Promotions;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Promotions;

public class PromotionsQueryTests : BaseIntegrationTest
{
    public PromotionsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_sees_the_promotions_they_offered_and_not_those_of_others()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PromotionDto>>(
            "/api/payment/promotions", JsonOptions);

        var own = PromotionSeed.All.Where(promotion => promotion.OwnerId == DemoUsers.Explorer);
        page!.Items.Select(promotion => promotion.Id).Should().BeEquivalentTo(own.Select(promotion => promotion.Id));
        page.Items.Should().NotContain(promotion => promotion.Id == PromotionSeed.AnotherOwnersPromotion.Id);
    }

    [Fact]
    public async Task Promotions_come_in_pages_with_the_total_of_all_of_them()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PromotionDto>>(
            "/api/payment/promotions?page=1&pageSize=2", JsonOptions);

        page!.Items.Should().HaveCount(2);
        page.TotalCount.Should().Be(
            PromotionSeed.All.Count(promotion => promotion.OwnerId == DemoUsers.Explorer));
    }

    [Fact]
    public async Task Promotion_shows_the_product_it_lowers_the_price_of_and_the_state_it_is_in()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PromotionDto>>(
            "/api/payment/promotions?pageSize=100", JsonOptions);

        var running = page!.Items.Single(promotion => promotion.Id == PromotionSeed.RunningPromotion.Id);
        running.ProductName.Should().Be(ProductSeed.DemoExplorersTour.Name);
        running.Percent.Should().Be(PromotionSeed.RunningPercent);
        running.Status.Should().Be(PromotionStatus.Running);
        page.Items.Single(promotion => promotion.Id == PromotionSeed.ScheduledPromotion.Id)
            .Status.Should().Be(PromotionStatus.Scheduled);
        page.Items.Single(promotion => promotion.Id == PromotionSeed.PastPromotion.Id)
            .Status.Should().Be(PromotionStatus.Past);
        page.Items.Single(promotion => promotion.Id == PromotionSeed.CancelledPromotion.Id)
            .Status.Should().Be(PromotionStatus.Cancelled);
    }

    [Fact]
    public async Task Owner_reads_one_of_their_promotions_for_the_form_that_changes_it()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var promotion = await client.GetFromJsonAsync<PromotionDto>(
            $"/api/payment/promotions/{PromotionSeed.ScheduledPromotion.Id}", JsonOptions);

        promotion!.Id.Should().Be(PromotionSeed.ScheduledPromotion.Id);
        promotion.ProductId.Should().Be(ProductSeed.DemoExplorersTour.Id);
        promotion.ProductName.Should().Be(ProductSeed.DemoExplorersTour.Name);
        promotion.Percent.Should().Be(PromotionSeed.ScheduledPromotion.Percent);
        promotion.StartsAt.Should().BeCloseTo(
            PromotionSeed.ScheduledPromotion.Period.StartsAt, TimeSpan.FromSeconds(1));
        promotion.Status.Should().Be(PromotionStatus.Scheduled);
    }

    [Fact]
    public async Task Promotion_of_another_owner_is_not_found_by_its_identifier()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"/api/payment/promotions/{PromotionSeed.AnotherOwnersPromotion.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Owner_sees_the_products_they_own_to_offer_a_promotion_on()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var products = await client.GetFromJsonAsync<List<OwnedProductDto>>(
            "/api/payment/promotions/owned-products", JsonOptions);

        products!.Select(product => product.Id).Should().Contain(ProductSeed.DemoExplorersTour.Id);
        products.Should().NotContain(product => product.Id == ProductSeed.TourOfAForgottenOwner.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_promotions()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/promotions");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_promotions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/payment/promotions");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
