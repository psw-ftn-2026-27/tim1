namespace Games.Application.GastroChallengeBrowsing;

public sealed record FinishedGastroChallengeDto(Guid Id, string Name, string Dish, string City, DateTime EndsAt);
