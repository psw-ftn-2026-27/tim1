using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using FluentAssertions;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityEndpointTests : BaseIntegrationTest
{
    public IdentityEndpointTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task New_user_registers_as_an_explorer_under_their_username()
    {
        var client = Factory.CreateClient();
        var request = new RegisterDto("new_explorer", "new-explorer@test.com", "BrandNewSecret1!");

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken);
        token.Claims.Should().Contain(claim => claim.Type == JwtRegisteredClaimNames.Sub);
        token.Claims.Should().Contain(claim => claim.Type == JwtRegisteredClaimNames.Name && claim.Value == "new_explorer");
        token.Claims.Should().Contain(claim => claim.Type == ClaimTypes.Role && claim.Value == "explorer");
    }

    [Fact]
    public async Task Email_can_be_registered_only_once()
    {
        var client = Factory.CreateClient();
        var request = new RegisterDto("another_name", UserSeed.Explorer.Email!, "BrandNewSecret1!");

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Username_can_be_registered_only_once_regardless_of_letter_case()
    {
        var client = Factory.CreateClient();
        var request = new RegisterDto("JELENA_P", "someone.else@test.com", "BrandNewSecret1!");
        using var arrangeContext = Factory.CreateContext<IdentityModuleDbContext>();
        var userCountBefore = arrangeContext.Users.Count();

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<IdentityModuleDbContext>();
        assertContext.Users.Count().Should().Be(userCountBefore);
    }

    [Fact]
    public async Task Username_that_breaks_the_rules_is_refused()
    {
        var client = Factory.CreateClient();
        var request = new RegisterDto("someone@test.com", "someone@test.com", "BrandNewSecret1!");
        using var arrangeContext = Factory.CreateContext<IdentityModuleDbContext>();
        var userCountBefore = arrangeContext.Users.Count();

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<IdentityModuleDbContext>();
        assertContext.Users.Count().Should().Be(userCountBefore);
    }

    [Fact]
    public async Task User_logs_in_with_their_username()
    {
        var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.JelenaPetrovic.UserName!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task User_logs_in_with_their_email_instead_of_the_username()
    {
        var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.JelenaPetrovic.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Account_from_before_usernames_logs_in_with_its_email()
    {
        var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.Explorer.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task User_cannot_log_in_with_a_wrong_password()
    {
        var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.JelenaPetrovic.UserName!, "WrongPassword1!");

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
