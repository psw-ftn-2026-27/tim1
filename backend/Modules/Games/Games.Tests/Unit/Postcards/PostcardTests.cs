using FluentAssertions;
using Games.Domain.Postcards;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Postcards;

public class PostcardTests
{
    [Theory]
    [InlineData(-1.01, 0, 1)]
    [InlineData(0, 1.01, 1)]
    [InlineData(double.NaN, 0, 1)]
    [InlineData(0, double.PositiveInfinity, 1)]
    [InlineData(0, 0, 0.99)]
    [InlineData(0, 0, 3.01)]
    public void A_crop_outside_the_template_limits_is_rejected(double horizontalOffset, double verticalOffset, double zoom)
    {
        var create = () => new PhotoCrop(horizontalOffset, verticalOffset, zoom);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_message_longer_than_the_limit_is_rejected()
    {
        var text = new string('a', PostcardMessage.MaxLength + 1);

        var create = () => new PostcardMessage(text);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_message_at_the_limit_is_kept()
    {
        var text = new string('a', PostcardMessage.MaxLength);

        var message = new PostcardMessage($" {text} ");

        message.Text.Should().Be(text);
    }

    [Fact]
    public void Changing_the_design_keeps_the_postcard_tied_to_the_completed_session()
    {
        var sessionId = Guid.NewGuid();
        var tourId = Guid.NewGuid();
        var completedAt = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var postcard = new Postcard(Guid.NewGuid(), sessionId, tourId, "Šetnja", completedAt,
            Guid.NewGuid(), new PhotoCrop(0, 0, 1), new PostcardMessage("Pozdrav"));
        var crop = new PhotoCrop(-1, 1, 3);

        postcard.UpdateDesign(null, crop, new PostcardMessage(null));

        postcard.SessionId.Should().Be(sessionId);
        postcard.TourId.Should().Be(tourId);
        postcard.TourName.Should().Be("Šetnja");
        postcard.CompletedAt.Should().Be(completedAt);
        postcard.PhotoId.Should().BeNull();
        postcard.Crop.Should().Be(crop);
        postcard.Message.Text.Should().BeEmpty();
    }

    [Fact]
    public void An_unknown_frame_design_cannot_be_saved()
    {
        var crop = new PhotoCrop(0, 0, 1);
        var message = new PostcardMessage(null);
        var postcard = new Postcard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Šetnja", DateTime.UtcNow,
            null, crop, message, PostcardFrame.Gilded);

        var update = () => postcard.UpdateDesign(null, crop, message, (PostcardFrame)99);

        update.Should().Throw<DomainException>();
        postcard.FrameDesign.Should().Be(PostcardFrame.Gilded);
    }
}
