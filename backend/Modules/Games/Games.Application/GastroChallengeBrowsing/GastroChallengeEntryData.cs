namespace Games.Application.GastroChallengeBrowsing;

/// <summary>What Games itself knows about an entry, before the venue's details are added to it.</summary>
public sealed record GastroChallengeEntryData(
    Guid Id,
    Guid VenueId,
    string DishName,
    string Description,
    decimal Price,
    Guid ImageId);
