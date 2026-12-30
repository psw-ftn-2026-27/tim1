namespace Games.Application.GastroChallengeTasting;

/// <summary>What Games itself knows about a compared dish, before the venue's name is added to it.</summary>
public sealed record ComparedDishData(Guid EntryId, Guid VenueId, string DishName, Guid ImageId);
