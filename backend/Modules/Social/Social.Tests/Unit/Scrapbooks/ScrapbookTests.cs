using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.Scrapbooks;
using Xunit;

namespace Social.Tests.Unit.Scrapbooks;

public class ScrapbookTests
{
    [Theory]
    [InlineData(1, 0, 0, -15)]
    [InlineData(8, 100, 100, 15)]
    public void Item_can_be_placed_on_the_very_edges_of_the_book(int page, double x, double y, double tilt)
    {
        var placing = () => new Placement(page, x, y, tilt, 1);

        placing.Should().NotThrow();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Item_cannot_be_on_a_page_the_scrapbook_does_not_have(int page)
    {
        var placing = () => new Placement(page, 50, 50, 0, 1);

        placing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-0.1, 50, 0)]
    [InlineData(100.1, 50, 0)]
    [InlineData(50, -0.1, 0)]
    [InlineData(50, 100.1, 0)]
    [InlineData(50, 50, -15.1)]
    [InlineData(50, 50, 15.1)]
    public void Item_outside_the_page_or_tilted_too_much_is_rejected(double x, double y, double tilt)
    {
        var placing = () => new Placement(1, x, y, tilt, 1);

        placing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Note_without_a_text_is_rejected(string text)
    {
        var writing = () => new ScrapbookNote(text, NoteColor.Yellow, PlacementOn(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Note_can_have_120_characters()
    {
        var text = new string('a', 120);

        var note = new ScrapbookNote(text, NoteColor.Yellow, PlacementOn(1));

        note.Text.Should().Be(text);
    }

    [Fact]
    public void Note_longer_than_120_characters_is_rejected()
    {
        var writing = () => new ScrapbookNote(new string('a', 121), NoteColor.Yellow, PlacementOn(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Note_of_an_unknown_color_is_rejected()
    {
        var writing = () => new ScrapbookNote("Vidikovac", (NoteColor)99, PlacementOn(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Sticker_of_an_unknown_kind_is_rejected()
    {
        var sticking = () => new ScrapbookSticker((StickerKind)99, PlacementOn(1));

        sticking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Page_can_have_eight_items_while_other_pages_have_their_own()
    {
        var scrapbook = new Scrapbook(WellKnownUsers.Explorer);

        scrapbook.Arrange([], Notes(8, page: 1), Stickers(8, page: 2), []);

        scrapbook.Notes.Should().HaveCount(8);
        scrapbook.Stickers.Should().HaveCount(8);
    }

    [Fact]
    public void Ninth_item_on_a_page_is_rejected_even_when_the_items_are_of_different_kinds()
    {
        var scrapbook = new Scrapbook(WellKnownUsers.Explorer);
        var postcardId = Guid.NewGuid();

        var arranging = () => scrapbook.Arrange(
            [new ScrapbookPostcard(postcardId, PlacementOn(1))], Notes(4, page: 1), Stickers(4, page: 1), [postcardId]);

        arranging.Should().Throw<DomainException>();
    }

    [Fact]
    public void Same_postcard_cannot_be_in_the_scrapbook_twice_even_on_different_pages()
    {
        var scrapbook = new Scrapbook(WellKnownUsers.Explorer);
        var postcardId = Guid.NewGuid();

        var arranging = () => scrapbook.Arrange(
            [new ScrapbookPostcard(postcardId, PlacementOn(1)), new ScrapbookPostcard(postcardId, PlacementOn(2))],
            [], [], [postcardId]);

        arranging.Should().Throw<DomainException>();
    }

    [Fact]
    public void Postcard_that_does_not_belong_to_the_owner_is_rejected()
    {
        var scrapbook = new Scrapbook(WellKnownUsers.Explorer);

        var arranging = () => scrapbook.Arrange(
            [new ScrapbookPostcard(Guid.NewGuid(), PlacementOn(1))], [], [], [Guid.NewGuid()]);

        arranging.Should().Throw<DomainException>();
    }

    private static Placement PlacementOn(int page) => new(page, 50, 50, 0, 1);

    private static List<ScrapbookNote> Notes(int count, int page)
    {
        return Enumerable.Range(1, count)
            .Select(_ => new ScrapbookNote("Vidikovac", NoteColor.Blue, PlacementOn(page)))
            .ToList();
    }

    private static List<ScrapbookSticker> Stickers(int count, int page)
    {
        return Enumerable.Range(1, count)
            .Select(_ => new ScrapbookSticker(StickerKind.Compass, PlacementOn(page)))
            .ToList();
    }
}
