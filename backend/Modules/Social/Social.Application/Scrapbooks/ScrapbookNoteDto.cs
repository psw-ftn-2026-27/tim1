using Social.Domain.Scrapbooks;

namespace Social.Application.Scrapbooks;

public sealed record ScrapbookNoteDto(string Text, NoteColor Color, PlacementDto Placement);
