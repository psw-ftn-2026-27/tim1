using FluentAssertions;
using Identity.Core;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class UsernameRulesTests
{
    [Theory]
    [InlineData("ana")]
    [InlineData("jelena_p")]
    [InlineData("Marko.Novak")]
    [InlineData("explorer2026")]
    [InlineData("a2345678901234567890")]
    public void Username_of_letters_digits_underscores_and_dots_is_allowed(string username)
    {
        var allowed = UsernameRules.IsValid(username);

        allowed.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("a23456789012345678901")]
    [InlineData("ana@test.com")]
    [InlineData("ana jovic")]
    [InlineData("đorđe")]
    public void Username_too_short_too_long_or_with_other_characters_is_refused(string username)
    {
        var allowed = UsernameRules.IsValid(username);

        allowed.Should().BeFalse();
    }
}
