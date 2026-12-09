using FluentAssertions;
using Identity.Core;
using Xunit;

namespace Identity.Tests.Unit.PasswordReset;

public sealed class PasswordResetTokenProviderTests
{
    [Fact]
    public void Reset_link_expires_after_one_hour()
    {
        var options = new PasswordResetTokenProviderOptions();

        options.TokenLifespan.Should().Be(TimeSpan.FromHours(1));
    }
}
