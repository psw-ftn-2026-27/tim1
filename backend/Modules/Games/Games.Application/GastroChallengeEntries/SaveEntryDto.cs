namespace Games.Application.GastroChallengeEntries;

public sealed record SaveEntryDto(string DishName, string Description, decimal Price, Guid ImageId);
