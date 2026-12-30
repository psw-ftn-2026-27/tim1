namespace Games.Application.GastroChallengeTasting;

/// <summary>
/// The explorer's tastings in a challenge. NextTastingAt is null before the first tasting and may
/// already have passed.
/// </summary>
public sealed record MyTastingsDto(
    IReadOnlyList<Guid> TastedEntryIds,
    DateTime? NextTastingAt,
    bool HasPendingComparison);
