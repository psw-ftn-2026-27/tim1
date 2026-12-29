using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.PartnershipApplying;
using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Infrastructure.Persistence;
using Hospitality.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Xunit;

namespace Hospitality.Tests.Integration.PartnershipApplying;

public class PartnershipApplyingCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/hospitality/applications";

    private static readonly SubmitApplicationDto Valid = new(
        "Čarda kod Mire", VenueType.Restaurant, "Kej 1, Novi Sad", 45.25, 19.85,
        "Mira Lukić", "carda@test.com", "+381 21 000 111", "Kupite jeftino na spam.example");

    public PartnershipApplyingCommandTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Visitor_without_an_account_submits_an_application()
    {
        var mailsBefore = Factory.Emails.SentTo(Valid.Email).Count;
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Valid, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        var stored = context.PartnershipApplications.Single(application => application.Email == Valid.Email);
        stored.Status.Should().Be(ApplicationStatus.Pending);
        stored.VenueName.Should().Be(Valid.VenueName);
        stored.Location.Should().Be(new GeoLocation(45.25, 19.85));
        var mails = Factory.Emails.SentTo(Valid.Email);
        mails.Should().HaveCount(mailsBefore + 1);
        // The form must not carry a visitor's text to an address nobody has verified.
        mails.Last().HtmlBody.Should().NotContain("spam.example").And.NotContain("Mire");
    }

    [Fact]
    public async Task Every_administrator_is_notified_of_a_new_application()
    {
        var client = Factory.CreateClient();

        await client.PostAsJsonAsync(Url, Valid, JsonOptions);

        using var context = Factory.CreateContext<HospitalityDbContext>();
        var id = context.PartnershipApplications.Single(application => application.Email == Valid.Email).Id;
        using var notificationsContext = Factory.CreateContext<NotificationsDbContext>();
        var notifications = notificationsContext.Notifications
            .Where(notification => notification.Link == $"/hospitality/admin/applications/{id}").ToList();
        // admin1 and admin2, whom the host creates in development.
        notifications.Should().HaveCount(2).And.OnlyContain(notification => notification.Type == NotificationType.Partnership);
    }

    [Fact]
    public async Task Address_with_a_pending_application_cannot_apply_again_in_any_letter_case()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Valid with { Email = "DUNAV@test.com" }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.PartnershipApplications.Count(application => application.Email == "dunav@test.com").Should().Be(1);
    }

    [Fact]
    public async Task Rejected_applicant_can_apply_again()
    {
        var client = Factory.CreateClient();
        var email = PartnershipApplicationSeed.RejectedBar.Email;

        var response = await client.PostAsJsonAsync(Url, Valid with { Email = email }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Application_without_a_location_is_refused()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Valid with { Latitude = null }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.PartnershipApplications.Any(application => application.Email == Valid.Email).Should().BeFalse();
    }

    [Fact]
    public async Task Requests_over_the_hourly_limit_are_refused()
    {
        using var limitedHost = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("RateLimiting:PublicFormRequestsPerHour", "1"));
        var client = limitedHost.CreateClient();
        await client.PostAsJsonAsync(Url, Valid, JsonOptions);

        var response = await client.PostAsJsonAsync(Url, Valid with { Email = "druga@test.com" }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.PartnershipApplications.Any(application => application.Email == Valid.Email).Should().BeTrue();
        context.PartnershipApplications.Any(application => application.Email == "druga@test.com").Should().BeFalse();
    }
}
