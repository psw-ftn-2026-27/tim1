using FluentAssertions;
using Games.Domain.GuessingRounds;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class SecretPlaceTests
{
    [Fact]
    public void Every_step_opens_more_of_the_photo_and_the_last_one_all_of_it()
    {
        var secret = new SecretPlace(Guid.NewGuid(), 1);

        var shares = Enumerable.Range(0, SecretPlace.LastPhotoStep + 1).Select(step => secret.CropAt(step).Share).ToList();

        shares.Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        shares[^1].Should().Be(1);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void Photo_has_no_steps_outside_its_range(int step)
    {
        var secret = new SecretPlace(Guid.NewGuid(), 0);

        var crop = () => secret.CropAt(step);

        crop.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Secret_place_requires_an_existing_frame(int frame)
    {
        var create = () => new SecretPlace(Guid.NewGuid(), frame);

        create.Should().Throw<DomainException>();
    }
}
