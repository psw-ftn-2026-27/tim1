using FluentAssertions;
using Identity.Contracts;
using Identity.Core;
using Identity.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityApiTests : BaseIntegrationTest
{
    public IdentityApiTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Search_without_text_returns_the_first_page_of_all_users_and_their_total()
    {
        var seededUsers = UserSeed.All.OfType<ApplicationUser>().ToList();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var result = await api.SearchUsersAsync("", 1, 50);

        result.TotalCount.Should().Be(seededUsers.Count);
        result.Items.Select(user => user.Id).Should().Contain(seededUsers.Select(user => user.Id));
    }

    [Fact]
    public async Task Search_narrows_to_users_whose_username_contains_the_text_regardless_of_letter_case()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var result = await api.SearchUsersAsync("MARKO", 1, 50);

        result.Items.Should().ContainSingle(user => user.Id == UserSeed.MarkoNovak.Id);
        result.Items.Should().NotContain(user => user.Id == UserSeed.AnaJovic.Id);
        result.Items.Should().NotContain(user => user.Id == UserSeed.Explorer.Id);
    }

    [Fact]
    public async Task Second_page_of_a_search_returns_users_after_the_first_page_and_the_total_stays_the_same()
    {
        var seededUsers = UserSeed.All.OfType<ApplicationUser>().OrderBy(user => user.UserName, StringComparer.Ordinal).ToList();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var result = await api.SearchUsersAsync("", 2, 1);

        result.TotalCount.Should().Be(seededUsers.Count);
        result.Items.Select(user => user.Id).Should().Equal(seededUsers[1].Id);
    }

    [Fact]
    public async Task Users_by_ids_returns_the_found_users_and_omits_the_ones_that_do_not_exist()
    {
        var missingId = Guid.NewGuid();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var result = await api.GetUsersAsync([UserSeed.Explorer.Id, UserSeed.MarkoNovak.Id, missingId]);

        result.Select(user => user.Id).Should().BeEquivalentTo([UserSeed.Explorer.Id, UserSeed.MarkoNovak.Id]);
        result.Should().Contain(user => user.Id == UserSeed.MarkoNovak.Id && user.DisplayName == UserSeed.MarkoNovak.UserName);
    }

    [Fact]
    public async Task User_with_a_username_is_shown_by_the_username_and_not_by_the_email()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var result = await api.GetUsersAsync([UserSeed.JelenaPetrovic.Id]);

        result.Should().ContainSingle(user => user.DisplayName == "jelena_p");
    }

    [Fact]
    public async Task Email_of_an_existing_user_is_returned()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var email = await api.GetEmailAsync(UserSeed.MarkoNovak.Id);

        email.Should().Be(UserSeed.MarkoNovak.Email);
    }

    [Fact]
    public async Task Email_of_an_unknown_user_is_null()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var email = await api.GetEmailAsync(Guid.NewGuid());

        email.Should().BeNull();
    }

    [Fact]
    public async Task Account_with_the_explorer_role_is_an_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var isExplorer = await api.IsExplorerAsync(UserSeed.Explorer.Id);

        isExplorer.Should().BeTrue();
    }

    [Fact]
    public async Task Administrator_is_not_an_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var isExplorer = await api.IsExplorerAsync(UserSeed.Administrator.Id);

        isExplorer.Should().BeFalse();
    }

    [Fact]
    public async Task Unknown_user_is_not_an_explorer()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IIdentityApi>();

        var isExplorer = await api.IsExplorerAsync(Guid.NewGuid());

        isExplorer.Should().BeFalse();
    }
}
