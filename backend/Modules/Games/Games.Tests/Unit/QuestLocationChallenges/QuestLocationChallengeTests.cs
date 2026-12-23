using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.QuestLocationChallenges;

public sealed class QuestLocationChallengeTests
{
    [Theory]
    [InlineData(false, "Look by the clock.")]
    [InlineData(true, null)]
    public void A_location_step_can_use_either_a_photo_or_text(bool hasPhoto, string? text)
    {
        var photoId = hasPhoto ? Guid.NewGuid() : (Guid?)null;

        var challenge = new QuestLocationChallenge(Guid.NewGuid(), new Location(45.25, 19.85),
            "Find the plaque.", text, photoId);

        challenge.TextClue.Should().Be(text);
        challenge.PhotoId.Should().Be(photoId);
    }

    [Fact]
    public void A_location_step_requires_a_clue()
    {
        var create = () => new QuestLocationChallenge(Guid.NewGuid(), new Location(45.25, 19.85),
            "Find the plaque.", "   ", null);

        create.Should().Throw<DomainException>();
    }
}
