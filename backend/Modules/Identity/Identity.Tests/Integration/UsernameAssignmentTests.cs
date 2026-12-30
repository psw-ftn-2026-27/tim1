using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Identity.Tests.Integration;

/// <summary>
/// The names are assigned when the application starts, before the seeds are in the database, so
/// these tests run the initializer again over the seeded accounts.
/// </summary>
public sealed class UsernameAssignmentTests : BaseIntegrationTest
{
    public UsernameAssignmentTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Accounts_with_the_same_part_before_the_at_sign_get_different_usernames()
    {
        await Initializer().StartAsync(CancellationToken.None);

        using var assertContext = Factory.CreateContext<IdentityModuleDbContext>();
        var first = assertContext.Users.Single(user => user.Id == UserSeed.AleksandarJovanovic.Id);
        var second = assertContext.Users.Single(user => user.Id == UserSeed.AleksandarJovanovicFromWork.Id);
        first.UserName.Should().Be("aleksandar.jovanovic");
        second.UserName.Should().Be("aleksandar.jovanovi1");
    }

    [Fact]
    public async Task Account_with_an_assigned_username_logs_in_with_its_email()
    {
        await Initializer().StartAsync(CancellationToken.None);
        var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.MarkoNovak.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken);
        token.Claims.Should().Contain(claim => claim.Type == JwtRegisteredClaimNames.Name && claim.Value == "marko.novak");
    }

    private IdentityModuleInitializer Initializer() =>
        Factory.Services.GetServices<IHostedService>().OfType<IdentityModuleInitializer>().Single();
}
