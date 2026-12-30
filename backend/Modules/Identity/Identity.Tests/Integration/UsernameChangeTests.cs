using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Contracts;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class UsernameChangeTests : BaseIntegrationTest
{
    public UsernameChangeTests(IdentityApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData("stari_mlin")]
    [InlineData("Stari_Mlin")]
    [InlineData("jelena p")]
    public async Task Username_that_is_taken_or_breaks_the_rules_is_refused(string username)
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var change = () => api.ChangeUsernameAsync(UserSeed.JelenaPetrovic.Id, username);

        await change.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<IdentityModuleDbContext>();
        assertContext.Users.Single(user => user.Id == UserSeed.JelenaPetrovic.Id)
            .UserName.Should().Be(UserSeed.JelenaPetrovic.UserName);
    }

    [Fact]
    public async Task User_can_change_only_the_letter_case_of_their_username()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        await api.ChangeUsernameAsync(UserSeed.JelenaPetrovic.Id, "Jelena_P");

        using var assertContext = Factory.CreateContext<IdentityModuleDbContext>();
        assertContext.Users.Single(user => user.Id == UserSeed.JelenaPetrovic.Id)
            .UserName.Should().Be("Jelena_P");
    }

    [Fact]
    public async Task After_the_change_the_user_logs_in_with_the_new_username_and_not_with_the_old_one()
    {
        var client = Factory.CreateClient();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        await api.ChangeUsernameAsync(UserSeed.JelenaPetrovic.Id, "jelena.putuje");

        var withNewName = await client.PostAsJsonAsync("/api/identity/login", new LoginDto("jelena.putuje", UserSeed.Password));
        var withOldName = await client.PostAsJsonAsync("/api/identity/login", new LoginDto(UserSeed.JelenaPetrovic.UserName!, UserSeed.Password));
        withNewName.StatusCode.Should().Be(HttpStatusCode.OK);
        withOldName.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
