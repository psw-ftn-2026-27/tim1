namespace Games.Application.GastroChallengeRanking;

public sealed record DuelDto(Guid OpponentEntryId, string OpponentVenueName, int Wins, int Losses);
