using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration.PartnershipReview;

public class PartnershipReviewQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/hospitality/applications";

    public PartnershipReviewQueryTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_the_newest_applications_first()
    {
        var expected = PartnershipApplicationSeed.All.Cast<PartnershipApplication>()
            .OrderByDescending(application => application.SubmittedAt).ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var page = await client.GetFromJsonAsync<PageResult<PartnershipApplicationSummaryDto>>(
            $"{Url}?page=1&pageSize=2", JsonOptions);

        page!.TotalCount.Should().Be(expected.Count);
        page.Items.Select(application => application.Id).Should().Equal(expected.Take(2).Select(application => application.Id));
    }

    [Fact]
    public async Task Status_narrows_the_list()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var page = await client.GetFromJsonAsync<PageResult<PartnershipApplicationSummaryDto>>(
            $"{Url}?status=Rejected", JsonOptions);

        page!.TotalCount.Should().Be(1);
        page.Items.Single().Id.Should().Be(PartnershipApplicationSeed.RejectedBar.Id);
    }

    [Fact]
    public async Task Administrator_sees_everything_the_applicant_entered()
    {
        var seeded = PartnershipApplicationSeed.DunavRestaurant;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var application = await client.GetFromJsonAsync<PartnershipApplicationDto>($"{Url}/{seeded.Id}", JsonOptions);

        application!.VenueName.Should().Be(seeded.VenueName);
        application.Latitude.Should().Be(seeded.Location.Latitude);
        application.Longitude.Should().Be(seeded.Location.Longitude);
        application.Email.Should().Be(seeded.Email);
        application.Phone.Should().Be(seeded.Phone);
        application.Message.Should().Be(seeded.Message);
    }

    [Fact]
    public async Task Unknown_application_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{Url}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Applications_are_hidden_from_everyone_but_administrators()
    {
        var anonymous = await Factory.CreateClient().GetAsync(Url);
        var explorer = await Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer").GetAsync(Url);

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        explorer.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
