using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Promotions;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Promotions;

public class PromotionsCommandTests : BaseIntegrationTest
{
    public PromotionsCommandTests(PaymentApiFactory factory) : base(factory) { }

    private static StartPromotionDto CreateStartDto(Guid productId, int percent, int startsInDays, int endsInDays)
    {
        var now = DateTime.UtcNow;
        return new StartPromotionDto(productId, percent, now.AddDays(startsInDays), now.AddDays(endsInDays));
    }

    [Fact]
    public async Task Owner_starts_a_promotion_on_their_product_and_it_joins_their_promotions()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var dto = CreateStartDto(ProductSeed.DemoExplorersTour.Id, 15, 2, 5);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.Promotions.Count(promotion => promotion.OwnerId == DemoUsers.Explorer);

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var stored = assertContext.Promotions
            .Where(promotion => promotion.OwnerId == DemoUsers.Explorer)
            .ToList();
        stored.Should().HaveCount(countBefore + 1);
        var started = stored.Single(promotion => promotion.Percent == 15);
        started.ProductId.Should().Be(ProductSeed.DemoExplorersTour.Id);
        started.Period.StartsAt.Should().BeCloseTo(dto.StartsAt, TimeSpan.FromSeconds(1));
        started.Period.EndsAt.Should().BeCloseTo(dto.EndsAt, TimeSpan.FromSeconds(1));
        started.CancelledAt.Should().BeNull();
    }

    [Fact]
    public async Task Promotion_whose_period_overlaps_one_that_is_not_over_is_not_started()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var dto = CreateStartDto(ProductSeed.DemoExplorersTour.Id, 15, 0, 2);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.Promotions.Count();

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Count().Should().Be(countBefore);
        var untouched = assertContext.Promotions.Single(promotion =>
            promotion.Id == PromotionSeed.RunningPromotion.Id);
        untouched.Percent.Should().Be(PromotionSeed.RunningPercent);
    }

    [Fact]
    public async Task Promotion_in_the_period_of_a_stopped_promotion_is_started()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var stopped = PromotionSeed.CancelledPromotion;
        var dto = new StartPromotionDto(
            ProductSeed.DemoExplorersTour.Id, 45, stopped.Period.StartsAt, stopped.Period.EndsAt);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.Promotions.Count();

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Count().Should().Be(countBefore + 1);
        assertContext.Promotions.Should().ContainSingle(promotion => promotion.Percent == 45);
    }

    [Fact]
    public async Task Promotion_over_a_product_that_is_not_registered_finds_no_product()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var dto = CreateStartDto(Guid.Parse("70000000-0000-0000-0000-000000000009"), 15, 2, 5);
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.Promotions.Count();

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Changed_promotion_keeps_the_new_discount_and_the_new_period()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var now = DateTime.UtcNow;
        var dto = new ChangePromotionDto(45, now.AddDays(11), now.AddDays(15));

        var response = await client.PutAsJsonAsync(
            $"/api/payment/promotions/{PromotionSeed.ScheduledPromotion.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var stored = assertContext.Promotions.Single(promotion =>
            promotion.Id == PromotionSeed.ScheduledPromotion.Id);
        stored.Percent.Should().Be(45);
        stored.Period.StartsAt.Should().BeCloseTo(dto.StartsAt, TimeSpan.FromSeconds(1));
        stored.Period.EndsAt.Should().BeCloseTo(dto.EndsAt, TimeSpan.FromSeconds(1));
        stored.ProductId.Should().Be(ProductSeed.DemoExplorersTour.Id);
    }

    [Fact]
    public async Task Changed_promotion_whose_period_overlaps_another_one_is_refused()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var now = DateTime.UtcNow;
        var dto = new ChangePromotionDto(45, now.AddDays(-1), now.AddDays(1));

        var response = await client.PutAsJsonAsync(
            $"/api/payment/promotions/{PromotionSeed.ScheduledPromotion.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Single(promotion => promotion.Id == PromotionSeed.ScheduledPromotion.Id)
            .Percent.Should().Be(PromotionSeed.ScheduledPromotion.Percent);
    }

    [Fact]
    public async Task Promotion_of_another_owner_is_not_changed()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var now = DateTime.UtcNow;
        var dto = new ChangePromotionDto(45, now.AddDays(1), now.AddDays(3));

        var response = await client.PutAsJsonAsync(
            $"/api/payment/promotions/{PromotionSeed.AnotherOwnersPromotion.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Single(promotion => promotion.Id == PromotionSeed.AnotherOwnersPromotion.Id)
            .Percent.Should().Be(PromotionSeed.AnotherOwnersPromotion.Percent);
    }

    [Fact]
    public async Task Stopped_promotion_stays_recorded_and_is_marked_as_stopped()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<PaymentDbContext>();
        var countBefore = arrangeContext.Promotions.Count();

        var response = await client.PostAsync(
            $"/api/payment/promotions/{PromotionSeed.RunningPromotion.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Count().Should().Be(countBefore);
        var stored = assertContext.Promotions.Single(promotion =>
            promotion.Id == PromotionSeed.RunningPromotion.Id);
        stored.CancelledAt.Should().NotBeNull();
        stored.Percent.Should().Be(PromotionSeed.RunningPercent);
    }

    [Fact]
    public async Task Promotion_that_is_over_is_not_stopped()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.PostAsync(
            $"/api/payment/promotions/{PromotionSeed.PastPromotion.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Single(promotion => promotion.Id == PromotionSeed.PastPromotion.Id)
            .CancelledAt.Should().BeNull();
    }

    [Fact]
    public async Task Promotion_of_another_owner_is_not_stopped()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.PostAsync(
            $"/api/payment/promotions/{PromotionSeed.AnotherOwnersPromotion.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Promotions.Single(promotion => promotion.Id == PromotionSeed.AnotherOwnersPromotion.Id)
            .CancelledAt.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_promotion()
    {
        var client = Factory.CreateClient();
        var dto = CreateStartDto(ProductSeed.DemoExplorersTour.Id, 15, 2, 5);

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_promotion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var dto = CreateStartDto(ProductSeed.DemoExplorersTour.Id, 15, 2, 5);

        var response = await client.PostAsJsonAsync("/api/payment/promotions", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_promotion()
    {
        var client = Factory.CreateClient();
        var now = DateTime.UtcNow;
        var dto = new ChangePromotionDto(45, now.AddDays(11), now.AddDays(15));

        var response = await client.PutAsJsonAsync(
            $"/api/payment/promotions/{PromotionSeed.ScheduledPromotion.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_promotion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var now = DateTime.UtcNow;
        var dto = new ChangePromotionDto(45, now.AddDays(11), now.AddDays(15));

        var response = await client.PutAsJsonAsync(
            $"/api/payment/promotions/{PromotionSeed.ScheduledPromotion.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_stop_a_promotion()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/payment/promotions/{PromotionSeed.RunningPromotion.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_stop_a_promotion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(
            $"/api/payment/promotions/{PromotionSeed.RunningPromotion.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
