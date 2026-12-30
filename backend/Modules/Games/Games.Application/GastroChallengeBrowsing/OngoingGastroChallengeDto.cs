namespace Games.Application.GastroChallengeBrowsing;

public sealed record OngoingGastroChallengeDto(Guid Id, string Name, string Dish, string City, DateTime EndsAt);
