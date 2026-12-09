using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class PasswordResetTests : BaseIntegrationTest
{
    private const string NewPassword = "FreshSecret2!";

    public PasswordResetTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Existing_account_gets_a_reset_link()
    {
        var user = UserSeed.Explorer;
        var mailsBefore = Factory.Emails.SentTo(user.Email!).Count;
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/forgot", new ForgotPasswordDto(user.Email!));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var mails = Factory.Emails.SentTo(user.Email!);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().HtmlBody.Should().Contain("/reset-password?userId=");
    }

    [Fact]
    public async Task Unknown_address_gets_the_same_answer_and_no_mail()
    {
        const string unknownEmail = "nobody.here@test.com";
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/forgot", new ForgotPasswordDto(unknownEmail));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.SentTo(unknownEmail).Should().BeEmpty();
    }

    [Fact]
    public async Task Valid_link_replaces_the_password()
    {
        var user = UserSeed.Explorer;
        var token = await ResetTokenOfAsync(user.Id);
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/reset",
            new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PasswordWorksAsync(user.Id, NewPassword)).Should().BeTrue();
        (await PasswordWorksAsync(user.Id, UserSeed.Password)).Should().BeFalse();
    }

    [Fact]
    public async Task Used_link_cannot_be_used_again()
    {
        var user = UserSeed.Explorer;
        var token = await ResetTokenOfAsync(user.Id);
        await ResetDirectlyAsync(user.Id, token, NewPassword);
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/reset",
            new ResetPasswordDto(user.Id, token, "AnotherSecret3!"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordWorksAsync(user.Id, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Password_that_breaks_the_rules_is_refused_and_the_old_one_still_works()
    {
        var user = UserSeed.Explorer;
        var token = await ResetTokenOfAsync(user.Id);
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/reset",
            new ResetPasswordDto(user.Id, token, "short"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordWorksAsync(user.Id, UserSeed.Password)).Should().BeTrue();
    }

    [Fact]
    public async Task Changed_password_is_announced_and_confirms_the_address()
    {
        var user = UserSeed.RecentlyRegisteredUnconfirmed;
        var token = await ResetTokenOfAsync(user.Id);
        var mailsBefore = Factory.Emails.SentTo(user.Email!).Count;
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/identity/password/reset",
            new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var mails = Factory.Emails.SentTo(user.Email!);
        mails.Should().HaveCount(mailsBefore + 1);
        mails.Last().Subject.Should().Be("Lozinka je promenjena");
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        context.Users.Single(stored => stored.Id == user.Id).EmailConfirmed.Should().BeTrue();
    }

    private async Task<string> ResetTokenOfAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        return await userManager.GeneratePasswordResetTokenAsync(user!);
    }

    private async Task ResetDirectlyAsync(Guid userId, string token, string password)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        await userManager.ResetPasswordAsync(user!, token, password);
    }

    private async Task<bool> PasswordWorksAsync(Guid userId, string password)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        return await userManager.CheckPasswordAsync(user!, password);
    }
}
