using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.PartnershipReview;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Infrastructure.Persistence;
using Hospitality.Tests.Integration.Seeds;
using Identity.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration.PartnershipReview;

public class PartnershipReviewCommandTests : BaseIntegrationTest
{
    public PartnershipReviewCommandTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Accepting_opens_the_account_and_the_venue_and_mails_the_invitation()
    {
        var application = PartnershipApplicationSeed.DunavRestaurant;
        var mailsBefore = Factory.Emails.SentTo(application.Email).Count;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            Url(application, "accept"), new AcceptApplicationDto("restoran_dunav"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        var stored = context.PartnershipApplications.Single(row => row.Id == application.Id);
        stored.Status.Should().Be(ApplicationStatus.Accepted);
        stored.DecidedBy.Should().Be(WellKnownUsers.Administrator);
        var venue = context.Venues.Single(row => row.OwnerId == application.Id);
        venue.Name.Should().Be(application.VenueName);
        venue.Location.Should().Be(application.Location);
        (await UserAsync(application.Id))!.DisplayName.Should().Be("restoran_dunav");
        var mails = Factory.Emails.SentTo(application.Email);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().HtmlBody.Should().Contain("restoran_dunav").And.Contain("/accept-invitation?userId=");
    }

    [Fact]
    public async Task Accepting_again_after_a_save_that_failed_uses_the_same_account()
    {
        var application = PartnershipApplicationSeed.MlinCafe;
        // What a failed save leaves behind: the account exists, the application still waits.
        using (var scope = Factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IIdentityApi>()
                .CreateVenueAccountAsync(application.Id, "kafe_mlin", application.Email);
        }
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            Url(application, "accept"), new AcceptApplicationDto("kafe_mlin"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.Venues.Count(venue => venue.OwnerId == application.Id).Should().Be(1);
    }

    [Fact]
    public async Task Application_whose_address_has_an_account_cannot_be_accepted_and_still_waits()
    {
        var application = PartnershipApplicationSeed.TakenAddress;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            Url(application, "accept"), new AcceptApplicationDto("tvrdjava"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.PartnershipApplications.Single(row => row.Id == application.Id).Status
            .Should().Be(ApplicationStatus.Pending);
        context.Venues.Any(venue => venue.OwnerId == application.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Rejecting_mails_the_reason_and_opens_no_account()
    {
        var application = PartnershipApplicationSeed.TakenAddress;
        var mailsBefore = Factory.Emails.SentTo(application.Email).Count;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            Url(application, "reject"), new RejectApplicationDto("Previse daleko od tura."));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        var stored = context.PartnershipApplications.Single(row => row.Id == application.Id);
        stored.Status.Should().Be(ApplicationStatus.Rejected);
        stored.RejectionReason.Should().Be("Previse daleko od tura.");
        var mails = Factory.Emails.SentTo(application.Email);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().HtmlBody.Should().Contain("Previse daleko od tura.");
        (await UserAsync(application.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Decided_application_cannot_be_accepted_and_no_account_is_opened()
    {
        var application = PartnershipApplicationSeed.RejectedBar;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            Url(application, "accept"), new AcceptApplicationDto("bar_ponoc"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await UserAsync(application.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Administrator_sends_the_invitation_of_an_accepted_application_again()
    {
        var application = PartnershipApplicationSeed.AcceptedVidikovac;
        using (var scope = Factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IIdentityApi>()
                .CreateVenueAccountAsync(application.Id, "vidikovac", application.Email);
        }
        var mailsBefore = Factory.Emails.SentTo(application.Email).Count;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(Url(application, "invitation"), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.SentTo(application.Email).Should().HaveCount(mailsBefore + 1);
    }

    [Fact]
    public async Task Application_that_was_not_accepted_has_no_invitation_to_send()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(Url(PartnershipApplicationSeed.RejectedBar, "invitation"), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("venue")]
    public async Task Only_an_administrator_decides(string role)
    {
        var application = PartnershipApplicationSeed.TakenAddress;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var accept = await client.PostAsJsonAsync(Url(application, "accept"), new AcceptApplicationDto("tvrdjava"));
        var reject = await client.PostAsJsonAsync(Url(application, "reject"), new RejectApplicationDto("Razlog"));

        accept.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        reject.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string Url(PartnershipApplication application, string action)
    {
        return $"/api/hospitality/applications/{application.Id}/{action}";
    }

    private async Task<IdentityUserDto?> UserAsync(Guid id)
    {
        using var scope = Factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<IIdentityApi>().GetUsersAsync([id])).SingleOrDefault();
    }
}
