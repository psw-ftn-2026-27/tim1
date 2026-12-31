using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.VenueNoticeReviewing;
using Hospitality.Tests.Integration.Seeds;
using Xunit;

namespace Hospitality.Tests.Integration.VenueNoticeReviewing;

public class VenueNoticeReviewingQueryTests : BaseIntegrationTest
{
    public VenueNoticeReviewingQueryTests(HospitalityApiFactory factory) : base(factory) { }

    private static string Url(DateOnly day) => $"/api/hospitality/venues/mine/notices?day={day:yyyy-MM-dd}";

    [Fact]
    public async Task Notices_of_a_day_arrive_grouped_by_the_hour_of_entry_and_a_cancelled_notice_is_not_counted()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var day = await client.GetFromJsonAsync<VenueNoticesDayDto>(Url(TourBookingSeed.Today.AddDays(3)), JsonOptions);

        day!.Capacity.Should().Be(VenueSeed.Vidikovac.HourlyCapacity);
        day.Hours.Select(hour => hour.Hour).Should().Equal(10, 14);
        day.Hours[0].Notices.Select(notice => notice.Id).Should().Equal(
            TourBookingSeed.AtTenInThreeDays.Notices[0].Id, TourBookingSeed.CancelledAtTenThirtyInThreeDays.Notices[0].Id);
        day.Hours[0].Occupied.Should().Be(TourBookingSeed.AtTenInThreeDays.People);
        day.Hours[1].Notices.Select(notice => notice.Id).Should().Equal(TourBookingSeed.AtTwoInThreeDays.Notices[0].Id);
        day.Hours[1].Occupied.Should().Be(TourBookingSeed.AtTwoInThreeDays.People);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task Notice_entering_at_half_past_midnight_belongs_to_that_day_and_not_the_previous_one(int daysAfterDeparture, bool listed)
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var day = await client.GetFromJsonAsync<VenueNoticesDayDto>(Url(TourBookingSeed.Today.AddDays(5 + daysAfterDeparture)), JsonOptions);

        day!.Hours.SelectMany(hour => hour.Notices).Any(notice => notice.Id == TourBookingSeed.LateInFiveDays.Notices[0].Id)
            .Should().Be(listed);
    }
}
