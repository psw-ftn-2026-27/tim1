using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Identity.Contracts;
using Identity.Core;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class VenueInvitationTests : BaseIntegrationTest
{
    private const string Password = "FreshSecret2!";
    private const string Username = "kafana_dunav";
    private const string Email = "dunav@test.com";

    private static readonly Guid VenueUserId = Guid.Parse("40000000-0000-0000-0000-000000000001");

    public VenueInvitationTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_account_has_the_venue_role_and_neither_a_password_nor_a_confirmed_address()
    {
        await CreateAccountAsync();

        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var user = context.Users.Single(stored => stored.Id == VenueUserId);
        user.UserName.Should().Be(Username);
        user.PasswordHash.Should().BeNull();
        user.EmailConfirmed.Should().BeFalse();
        user.RegisteredAt.Should().NotBeNull();
        context.UserRoles.Where(userRole => userRole.UserId == VenueUserId)
            .Select(userRole => userRole.RoleId).Should().Equal(RoleSeed.Venue.Id);
    }

    [Fact]
    public async Task Creating_the_same_account_again_changes_nothing()
    {
        await CreateAccountAsync();

        await CreateAccountAsync();

        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Count(user => user.Email == Email).Should().Be(1);
    }

    [Theory]
    [InlineData("a b", Email)]
    [InlineData("jelena_p", Email)]
    [InlineData(Username, "EXPLORER@test.com")]
    public async Task Invalid_or_taken_username_and_taken_address_are_refused(string username, string email)
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var create = () => api.CreateVenueAccountAsync(VenueUserId, username, email);

        await create.Should().ThrowAsync<DomainException>();
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Any(user => user.Id == VenueUserId).Should().BeFalse();
    }

    [Fact]
    public async Task Invitation_link_sets_the_password_and_confirms_the_address()
    {
        var token = await InviteAsync();
        var client = Factory.CreateClient();

        var response = await AcceptAsync(client, token, Password);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Single(user => user.Id == VenueUserId).EmailConfirmed.Should().BeTrue();
        var login = await client.PostAsJsonAsync("/api/identity/login", new LoginDto(Username, Password));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Used_link_cannot_be_used_again()
    {
        var token = await InviteAsync();
        var client = Factory.CreateClient();
        await AcceptAsync(client, token, Password);

        var response = await AcceptAsync(client, token, "AnotherSecret3!");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var login = await client.PostAsJsonAsync("/api/identity/login", new LoginDto(Username, Password));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Password_that_breaks_the_rules_is_refused_and_the_link_still_works()
    {
        var token = await InviteAsync();
        var client = Factory.CreateClient();

        var refused = await AcceptAsync(client, token, "short");

        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using (var context = Factory.CreateContext<IdentityModuleDbContext>())
        {
            context.Users.Single(user => user.Id == VenueUserId).EmailConfirmed.Should().BeFalse();
        }
        var accepted = await AcceptAsync(client, token, Password);
        accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task New_invitation_makes_the_earlier_link_invalid()
    {
        var earlierToken = await InviteAsync();
        var newToken = await SendAsync();
        var client = Factory.CreateClient();

        var earlier = await AcceptAsync(client, earlierToken, Password);
        var current = await AcceptAsync(client, newToken, Password);

        earlier.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        current.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Activated_account_gets_no_invitation()
    {
        var token = await InviteAsync();
        await AcceptAsync(Factory.CreateClient(), token, Password);
        var mailsBefore = Factory.Emails.SentTo(Email).Count;

        var send = SendAsync;

        await send.Should().ThrowAsync<DomainException>();
        Factory.Emails.SentTo(Email).Should().HaveCount(mailsBefore);
    }

    [Fact]
    public async Task Password_reset_token_does_not_open_an_invited_account()
    {
        await InviteAsync();
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(VenueUserId.ToString());
        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user!);

        var response = await AcceptAsync(Factory.CreateClient(), resetToken, Password);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Removal_keeps_an_invited_account_that_was_not_activated_in_time()
    {
        using var scope = Factory.Services.CreateScope();
        var removal = scope.ServiceProvider.GetRequiredService<UnconfirmedAccountRemoval>();

        await removal.RemoveExpiredAsync();

        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Any(user => user.Id == UserSeed.LongInvitedVenue.Id).Should().BeTrue();
        context.Users.Any(user => user.Id == UserSeed.LongUnconfirmed.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Administrator_ids_hold_only_administrators()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var administratorIds = await api.GetAdministratorIdsAsync();

        administratorIds.Should().Equal(UserSeed.Administrator.Id);
    }

    private async Task CreateAccountAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IIdentityApi>()
            .CreateVenueAccountAsync(VenueUserId, Username, Email);
    }

    private async Task<string> InviteAsync()
    {
        await CreateAccountAsync();
        return await SendAsync();
    }

    // Returns the token of the link in the mail, the way the owner receives it.
    private async Task<string> SendAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IIdentityApi>().SendVenueInvitationAsync(VenueUserId);
        var body = WebUtility.HtmlDecode(Factory.Emails.SentTo(Email).Last().HtmlBody);
        body.Should().Contain(Username);
        return Uri.UnescapeDataString(Regex.Match(body, "/accept-invitation\\?userId=[^&]+&token=([^\"]+)").Groups[1].Value);
    }

    private static Task<HttpResponseMessage> AcceptAsync(HttpClient client, string token, string password)
    {
        return client.PostAsJsonAsync("/api/identity/invitation/accept",
            new AcceptInvitationDto(VenueUserId, token, password));
    }
}
