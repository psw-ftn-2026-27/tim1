using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shared.Api;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class EmailConfirmationTests : BaseIntegrationTest
{
    public EmailConfirmationTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task New_user_gets_a_confirmation_link_and_starts_unconfirmed()
    {
        var client = Factory.CreateClient();
        var request = new RegisterDto("first_trip", "first.trip@test.com", "BrandNewSecret1!");
        var mailsBefore = Factory.Emails.SentTo(request.Email).Count;

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        EmailVerifiedClaimOf(body!).Should().Be("false");
        var mails = Factory.Emails.SentTo(request.Email);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().HtmlBody.Should().Contain("/confirm-email?userId=");
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var user = context.Users.Single(user => user.Email == request.Email);
        user.EmailConfirmed.Should().BeFalse();
        user.RegisteredAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Valid_link_confirms_the_address()
    {
        var token = await ConfirmationTokenOfAsync(UserSeed.RecentlyRegisteredUnconfirmed.Id);
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/email-confirmation",
            new ConfirmEmailDto(UserSeed.RecentlyRegisteredUnconfirmed.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<EmailConfirmationResultDto>();
        body!.WasAlreadyConfirmed.Should().BeFalse();
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Single(user => user.Id == UserSeed.RecentlyRegisteredUnconfirmed.Id).EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Wrong_link_leaves_the_address_unconfirmed()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/email-confirmation",
            new ConfirmEmailDto(UserSeed.RecentlyRegisteredUnconfirmed.Id, "not-a-token"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Single(user => user.Id == UserSeed.RecentlyRegisteredUnconfirmed.Id).EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task Link_of_an_already_confirmed_account_changes_nothing()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/email-confirmation",
            new ConfirmEmailDto(UserSeed.Explorer.Id, "any-token"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<EmailConfirmationResultDto>();
        body!.WasAlreadyConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task New_link_makes_the_earlier_link_invalid()
    {
        var user = UserSeed.RecentlyRegisteredUnconfirmed;
        var earlierToken = await ConfirmationTokenOfAsync(user.Id);
        var mailsBefore = Factory.Emails.SentTo(user.Email!).Count;
        var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsync("/api/identity/email-confirmation/resend", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.SentTo(user.Email!).Should().HaveCount(mailsBefore + 1);
        (await IsConfirmationTokenValidAsync(user.Id, earlierToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Confirmed_account_gets_no_new_link()
    {
        var user = UserSeed.Explorer;
        var mailsBefore = Factory.Emails.SentTo(user.Email!).Count;
        var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsync("/api/identity/email-confirmation/resend", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.SentTo(user.Email!).Should().HaveCount(mailsBefore);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000002", "true")]
    [InlineData("30000000-0000-0000-0000-000000000001", "false")]
    public async Task New_token_tells_whether_the_address_is_confirmed(string userId, string expectedClaim)
    {
        var client = Factory.CreateClientFor(Guid.Parse(userId), "explorer");

        var response = await client.PostAsync("/api/identity/token", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        EmailVerifiedClaimOf(body!).Should().Be(expectedClaim);
    }

    [Fact]
    public async Task Resending_requires_a_logged_in_user()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/identity/email-confirmation/resend", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Removal_deletes_only_accounts_unconfirmed_for_more_than_seven_days()
    {
        using var scope = Factory.Services.CreateScope();
        var removal = scope.ServiceProvider.GetRequiredService<UnconfirmedAccountRemoval>();

        await removal.RemoveExpiredAsync();

        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Any(user => user.Id == UserSeed.LongUnconfirmed.Id).Should().BeFalse();
        context.Users.Any(user => user.Id == UserSeed.RecentlyRegisteredUnconfirmed.Id).Should().BeTrue();
        context.Users.Any(user => user.Id == UserSeed.Explorer.Id).Should().BeTrue();
        context.Users.Any(user => user.Id == UserSeed.AnaJovic.Id).Should().BeTrue();
    }

    private async Task<string> ConfirmationTokenOfAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        return await userManager.GenerateEmailConfirmationTokenAsync(user!);
    }

    private async Task<bool> IsConfirmationTokenValidAsync(Guid userId, string token)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        return await userManager.VerifyUserTokenAsync(
            user!, userManager.Options.Tokens.EmailConfirmationTokenProvider, UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, token);
    }

    private static string? EmailVerifiedClaimOf(AccessTokenDto body)
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
        return token.Claims.SingleOrDefault(claim => claim.Type == AuthorizationPolicies.EmailVerifiedClaim)?.Value;
    }
}
