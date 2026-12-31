using System.Net;
using Exploration.Domain.TourBookings;
using Exploration.Infrastructure.Persistence;
using FluentAssertions;
using Hospitality.Tests.Integration.Seeds;
using Xunit;

namespace Hospitality.Tests.Integration.VenueNoticeReviewing;

public class VenueNoticeReviewingCommandTests : BaseIntegrationTest
{
    private static readonly TourBooking Booking = TourBookingSeed.PendingInTwoDays;
    private static readonly Guid VidikovacNoticeId = Booking.Notices[0].Id;

    public VenueNoticeReviewingCommandTests(HospitalityApiFactory factory) : base(factory) { }

    private static string ConfirmUrl(Guid noticeId) => $"/api/hospitality/venues/mine/notices/{noticeId}/confirm";

    private static string RejectUrl(Guid noticeId) => $"/api/hospitality/venues/mine/notices/{noticeId}/reject";

    [Fact]
    public async Task Owner_confirms_a_notice_of_their_venue_and_it_is_stored_confirmed()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var response = await client.PostAsync(ConfirmUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        StoredStatuses().Should().Equal(NoticeStatus.Confirmed, NoticeStatus.Pending);
    }

    [Fact]
    public async Task Owner_rejects_a_notice_and_every_other_notice_of_the_booking_is_cancelled()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var response = await client.PostAsync(RejectUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        StoredStatuses().Should().Equal(NoticeStatus.Rejected, NoticeStatus.Cancelled);
    }

    [Fact]
    public async Task Owner_cannot_confirm_a_notice_of_another_venue_and_it_stays_pending()
    {
        var client = Factory.CreateClientFor(VenueSeed.PodrumOwner, "venue");

        var response = await client.PostAsync(ConfirmUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredStatuses().Should().Equal(NoticeStatus.Pending, NoticeStatus.Pending);
    }

    [Fact]
    public async Task User_without_a_venue_cannot_confirm_a_notice_and_it_stays_pending()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var response = await client.PostAsync(ConfirmUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredStatuses().Should().Equal(NoticeStatus.Pending, NoticeStatus.Pending);
    }

    [Fact]
    public async Task Visitor_without_an_account_cannot_confirm_a_notice()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(ConfirmUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Visitor_without_an_account_cannot_reject_a_notice()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(RejectUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("administrator")]
    public async Task Only_a_venue_owner_confirms_a_notice(string role)
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, role);

        var response = await client.PostAsync(ConfirmUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("administrator")]
    public async Task Only_a_venue_owner_rejects_a_notice(string role)
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, role);

        var response = await client.PostAsync(RejectUrl(VidikovacNoticeId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private List<NoticeStatus> StoredStatuses()
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        return context.TourBookings.Single(booking => booking.Id == Booking.Id).Notices.Select(notice => notice.Status).ToList();
    }
}
