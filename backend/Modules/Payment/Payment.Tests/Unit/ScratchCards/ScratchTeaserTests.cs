using FluentAssertions;
using Payment.Domain.ScratchCards;
using Xunit;

namespace Payment.Tests.Unit.ScratchCards;

public class ScratchTeaserTests
{
    [Fact]
    public void Different_discounts_are_teased_with_the_largest_one()
    {
        var teaser = ScratchTeaser.Of([20, 35, 20]);

        teaser.Should().Be(new ScratchTeaser(35, false));
    }

    [Fact]
    public void Equal_discounts_are_teased_as_one()
    {
        var teaser = ScratchTeaser.Of([20, 20]);

        teaser.Should().Be(new ScratchTeaser(20, true));
    }

    [Fact]
    public void Nothing_to_get_gives_no_teaser()
    {
        var teaser = ScratchTeaser.Of([]);

        teaser.Should().BeNull();
    }
}
