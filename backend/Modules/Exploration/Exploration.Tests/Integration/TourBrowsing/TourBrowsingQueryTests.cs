using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourBrowsing;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourBrowsing;

public class TourBrowsingQueryTests : BaseIntegrationTest
{
    private static readonly Tour[] ListedTours = [TourSeed.PublishedVineyards, TourSeed.PublishedMonasteries, TourSeed.PublishedLakeside, TourSeed.PublishedIronGate, TourSeed.PublishedBelgradeFortress];

    public TourBrowsingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Only_published_tours_are_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published", JsonOptions);

        tours!.Items.Should().OnlyContain(tour => tour.Status == TourStatus.Published);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.FortressWalk.Id);
        tours.TotalCount.Should().Be(ListedTours.Length);
    }

    // The domain no longer allows such a tour, so the row is changed past it, as old data has it.
    [Fact]
    public async Task A_published_tour_without_keypoints_is_left_out_of_the_list()
    {
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        await arrangeContext.Database.ExecuteSqlAsync(
            $"""UPDATE exploration."Tours" SET "Keypoints" = NULL WHERE "Id" = {TourSeed.PublishedVineyards.Id}""");
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published", JsonOptions);

        tours!.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.TotalCount.Should().Be(ListedTours.Length - 1);
    }

    [Fact]
    public async Task Published_tours_are_listed_page_by_page()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?page=2&pageSize=1", JsonOptions);

        tours!.Items.Should().ContainSingle();
        tours.TotalCount.Should().Be(ListedTours.Length);
    }

    [Fact]
    public async Task Tours_are_found_by_part_of_the_title_regardless_of_letter_case()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?title=vINOGRADI", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedVineyards.Id);
    }

    [Theory]
    [InlineData("vinogradi sremskih")]
    [InlineData("vinogradi sremskih karlovaca")]
    [InlineData("vinogradj")]
    public async Task Tours_are_found_by_title_without_diacritics_or_with_a_typo(string title)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>($"/api/exploration/tours/published?title={title}", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
    }

    [Theory]
    [InlineData("probojnicu dunava")]
    [InlineData("lepenski vir")]
    public async Task Tours_are_found_by_description_or_public_keypoint_name_like_in_the_global_search(string title)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>($"/api/exploration/tours/published?title={title}", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedIronGate.Id);
    }

    [Fact]
    public async Task Tours_are_not_found_by_the_name_of_a_hidden_keypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?title=golubacki grad", JsonOptions);

        tours!.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedIronGate.Id);
    }

    [Fact]
    public async Task Tours_are_listed_when_they_have_at_least_one_of_the_chosen_difficulties()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?difficulties=Moderate&difficulties=Hard", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedMonasteries.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedLakeside.Id);
        tours.Items.Should().OnlyContain(tour => tour.Difficulty == TourDifficulty.Moderate || tour.Difficulty == TourDifficulty.Hard);
    }

    [Fact]
    public async Task Tours_are_listed_when_they_have_a_time_for_at_least_one_of_the_chosen_transports()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?transports=Bicycle&transports=Car", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedMonasteries.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedLakeside.Id);
        tours.Items.Should().OnlyContain(tour => tour.TransportTimes.Any(time => time.Transport == TransportMode.Bicycle || time.Transport == TransportMode.Car));
    }

    [Fact]
    public async Task Tours_are_listed_only_when_they_have_all_the_added_tags()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?tags=priroda&tags=vino", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.Items.Should().OnlyContain(tour => tour.Tags.Contains("priroda") && tour.Tags.Contains("vino"));
    }

    [Fact]
    public async Task Tours_matching_every_kind_of_criterion_at_once_are_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?title=fruš&difficulties=Hard&transports=Car&tags=istorija&minPrice=500&maxPrice=1000", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedMonasteries.Id);
    }

    [Fact]
    public async Task Tours_missing_one_kind_of_criterion_are_not_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?title=fruš&difficulties=Easy&transports=Car&tags=istorija", JsonOptions);

        tours!.Items.Should().BeEmpty();
        tours.TotalCount.Should().Be(0);
    }

    [Theory]
    [InlineData("DifficultyAscending", false)]
    [InlineData("DifficultyDescending", true)]
    public async Task Tours_are_sorted_by_difficulty_from_easy_to_hard_and_the_direction_reverses_the_order(string sort, bool reversed)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>($"/api/exploration/tours/published?sort={sort}", JsonOptions);

        var published = ListedTours.Select(tour => tour.Difficulty);
        var expected = reversed ? published.OrderByDescending(difficulty => difficulty) : published.OrderBy(difficulty => difficulty);
        tours!.Items.Select(tour => tour.Difficulty).Should().Equal(expected);
    }

    [Fact]
    public async Task Without_criteria_and_sorting_all_published_tours_are_listed_from_the_most_recently_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published", JsonOptions);

        var expectedIds = ListedTours
            .OrderByDescending(tour => tour.PublishedAt)
            .Select(tour => tour.Id);
        tours!.Items.Select(tour => tour.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Tours_with_a_price_inside_the_range_are_listed_with_their_price_and_others_are_not()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?minPrice=500&maxPrice=1000", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedVineyards.Id).Which.Price.Should().Be(TourPriceSeed.Vineyards);
        tours.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedMonasteries.Id).Which.Price.Should().Be(TourPriceSeed.Monasteries);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedLakeside.Id);
        tours.Items.Should().OnlyContain(tour => tour.Price >= 500 && tour.Price <= 1000);
    }

    [Fact]
    public async Task A_free_tour_is_listed_with_price_zero_when_the_range_starts_at_zero()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?minPrice=0&maxPrice=0", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedLakeside.Id).Which.Price.Should().Be(0);
    }

    [Fact]
    public async Task A_published_tour_not_registered_in_payment_is_not_listed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published", JsonOptions);

        tours!.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedUnregistered.Id);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
    }

    [Theory]
    [InlineData("PriceAscending", false)]
    [InlineData("PriceDescending", true)]
    public async Task Tours_are_sorted_by_price_and_tied_tours_come_from_the_most_recently_published(string sort, bool reversed)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>($"/api/exploration/tours/published?sort={sort}", JsonOptions);

        var byPrice = reversed
            ? ListedTours.OrderByDescending(tour => PriceOf(tour))
            : ListedTours.OrderBy(tour => PriceOf(tour));
        var expectedIds = byPrice.ThenByDescending(tour => tour.PublishedAt).Select(tour => tour.Id);
        tours!.Items.Select(tour => tour.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Tours_with_a_length_exactly_on_the_range_limits_are_listed_and_longer_ones_are_not()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?minLength=2.5&maxLength=3.2", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedBelgradeFortress.Id);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedIronGate.Id);
        tours.Items.Should().OnlyContain(tour => tour.Length >= 2.5 && tour.Length <= 3.2);
    }

    [Fact]
    public async Task Tours_with_at_least_one_keypoint_inside_the_circle_are_listed_and_tours_with_all_keypoints_outside_are_not()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?centerLatitude=44.6625&centerLongitude=21.6814&radiusKm=5", JsonOptions);

        tours!.Items.Should().ContainSingle(tour => tour.Id == TourSeed.PublishedIronGate.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedBelgradeFortress.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
    }

    [Fact]
    public async Task Search_with_a_partially_given_area_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/exploration/tours/published?centerLatitude=44.6625&centerLongitude=21.6814");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_published_tours()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/exploration/tours/published");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Non_buyer_gets_the_basic_data_of_a_tour_and_only_its_visible_keypoints_without_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = TourSeed.PublishedSoldTrail;

        var preview = await client.GetFromJsonAsync<TourPreviewDto>($"/api/exploration/tours/{seeded.Id}/preview", JsonOptions);

        preview!.Tour.Name.Should().Be(seeded.Name);
        preview.Tour.Description.Should().Be(seeded.Description);
        preview.Tour.Length.Should().Be(seeded.Length);
        preview.IsAuthor.Should().BeFalse();
        preview.HasPurchased.Should().BeFalse();
        preview.KeypointCount.Should().Be(seeded.Keypoints.Count);
        preview.Keypoints.Select(keypoint => keypoint.Id).Should().Equal(seeded.Keypoints[0].Id);
        preview.Keypoints.Select(keypoint => keypoint.Position).Should().Equal(1);
        preview.Keypoints.Should().OnlyContain(keypoint => keypoint.Secret == null);
    }

    [Fact]
    public async Task Buyer_gets_the_flag_that_they_bought_the_tour_and_all_its_keypoints_without_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TourSeed.PublishedSoldTrail;

        var preview = await client.GetFromJsonAsync<TourPreviewDto>($"/api/exploration/tours/{seeded.Id}/preview", JsonOptions);

        preview!.HasPurchased.Should().BeTrue();
        preview.IsAuthor.Should().BeFalse();
        preview.Keypoints.Select(keypoint => keypoint.Id).Should().Equal(seeded.Keypoints.Select(keypoint => keypoint.Id));
        preview.Keypoints.Should().OnlyContain(keypoint => keypoint.Secret == null);
    }

    // The preview DTO has no field for a leg story, so the text is looked for in the response itself.
    // The seeded story has ASCII letters only, because JSON may escape the others.
    [Fact]
    public async Task Buyer_does_not_get_any_leg_story_in_the_preview()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TourSeed.PublishedSoldTrail;

        var preview = await client.GetStringAsync($"/api/exploration/tours/{seeded.Id}/preview");

        preview.Should().Contain(seeded.Keypoints[1].Id.ToString());
        preview.Should().NotContain(seeded.Keypoints[1].LegStory);
    }

    // Looked for in the response itself, for the same reason as the leg story above.
    [Fact]
    public async Task Buyer_does_not_get_the_name_or_the_story_of_any_storypoint_in_the_preview()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TourSeed.PublishedSoldTrail;

        var preview = await client.GetStringAsync($"/api/exploration/tours/{seeded.Id}/preview");

        preview.Should().Contain(seeded.Keypoints[1].Id.ToString());
        preview.Should().NotContainAny(seeded.Storypoints.Select(storypoint => storypoint.Name));
        preview.Should().NotContainAny(seeded.Storypoints.Select(storypoint => storypoint.Story));
    }

    [Fact]
    public async Task Author_gets_all_keypoints_of_their_tour_with_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = TourSeed.PublishedSoldTrail;

        var preview = await client.GetFromJsonAsync<TourPreviewDto>($"/api/exploration/tours/{seeded.Id}/preview", JsonOptions);

        preview!.IsAuthor.Should().BeTrue();
        preview.Keypoints.Select(keypoint => keypoint.Id).Should().Equal(seeded.Keypoints.Select(keypoint => keypoint.Id));
        preview.Keypoints.Single(keypoint => keypoint.Id == seeded.Keypoints[1].Id).Secret.Should().Be(seeded.Keypoints[1].Secret);
    }

    [Fact]
    public async Task Preview_of_a_tour_that_does_not_exist_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/exploration/tours/{Guid.NewGuid()}/preview");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_preview_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/tours/{TourSeed.PublishedSoldTrail.Id}/preview");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Non_buyer_gets_the_image_of_a_visible_keypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(PreviewImageUrl(TourSeed.PublishedSoldTrail, 0));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(ExplorationApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Non_buyer_cannot_get_the_image_of_a_hidden_keypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(PreviewImageUrl(TourSeed.PublishedSoldTrail, 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_get_the_image_of_a_keypoint()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(PreviewImageUrl(TourSeed.PublishedSoldTrail, 0));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string PreviewImageUrl(Tour tour, int keypointIndex) =>
        $"/api/exploration/tours/{tour.Id}/preview/keypoints/{tour.Keypoints[keypointIndex].Id}/image";

    private static decimal PriceOf(Tour tour)
    {
        if (tour.Id == TourSeed.PublishedVineyards.Id) return TourPriceSeed.Vineyards;
        if (tour.Id == TourSeed.PublishedMonasteries.Id) return TourPriceSeed.Monasteries;
        if (tour.Id == TourSeed.PublishedIronGate.Id) return TourPriceSeed.IronGate;
        if (tour.Id == TourSeed.PublishedBelgradeFortress.Id) return TourPriceSeed.BelgradeFortress;
        return TourPriceSeed.Lakeside;
    }

    [Fact]
    public async Task Published_tours_carry_an_estimate_and_the_best_departures_when_they_have_opening_hours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>("/api/exploration/tours/published?pageSize=100", JsonOptions);

        var seededFortress = TourSeed.PublishedBelgradeFortress;
        var fortress = tours!.Items.Single(tour => tour.Id == seededFortress.Id).Summary!;
        fortress.Transport.Should().Be(TransportMode.Walking);
        fortress.EstimatedMinutes.Should().Be(seededFortress.TransportTimes[0].Minutes
            + AvailabilityScheduleSeed.BelgradeFortressWithWeekdayHours.StayMinutesAt(seededFortress.Keypoints[0].Id));
        fortress.BestDepartures.Sum(run => ((int)run.LastDay - (int)run.FirstDay + 7) % 7 + 1).Should().Be(7);
        fortress.BestDepartures[0].FirstDay.Should().Be(DayOfWeek.Monday);
        fortress.BestDepartures.Should().Contain(run => run.From == null);

        var vineyards = tours.Items.Single(tour => tour.Id == TourSeed.PublishedVineyards.Id).Summary!;
        vineyards.Transport.Should().Be(TransportMode.Bicycle);
        vineyards.EstimatedMinutes.Should().Be(60);
        vineyards.BestDepartures.Should().BeEmpty();
    }

    // The Kalemegdan schedule opens its first keypoint on Mondays and Fridays at 09:00.
    [Fact]
    public async Task Visit_time_keeps_the_tours_that_fit_and_reports_their_wait()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>(
            "/api/exploration/tours/published?pageSize=100&visitDate=2027-01-04&visitDeparture=08:40", JsonOptions);

        tours!.Items.Single(tour => tour.Id == TourSeed.PublishedBelgradeFortress.Id).VisitWaitMinutes.Should().Be(20);
        tours.Items.Single(tour => tour.Id == TourSeed.PublishedVineyards.Id).VisitWaitMinutes.Should().Be(0);
        tours.TotalCount.Should().Be(tours.Items.Count);
    }

    [Fact]
    public async Task Visit_time_leaves_out_a_tour_that_would_skip_a_keypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var tours = await client.GetFromJsonAsync<PageResult<PricedTourDto>>(
            "/api/exploration/tours/published?pageSize=100&visitDate=2027-01-03&visitDeparture=09:00", JsonOptions);

        tours!.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedBelgradeFortress.Id);
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedVineyards.Id);
    }

    [Fact]
    public async Task Visit_time_without_a_departure_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/exploration/tours/published?visitDate=2027-01-04");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
