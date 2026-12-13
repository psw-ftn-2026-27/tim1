using Exploration.Domain.TourReviews;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class TourReviewContentTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_must_be_from_one_to_five(int rating)
    {
        var creating = () => new TourReviewContent(rating, "Odlična tura.", []);

        creating.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_requires_a_comment(string comment)
    {
        var creating = () => new TourReviewContent(4, comment, []);

        creating.Should().Throw<DomainException>();
    }

    [Fact]
    public void Review_cannot_show_the_same_image_twice()
    {
        var imageId = Guid.NewGuid();

        var creating = () => new TourReviewContent(4, "Odlična tura.", [imageId, imageId]);

        creating.Should().Throw<DomainException>();
    }
}
