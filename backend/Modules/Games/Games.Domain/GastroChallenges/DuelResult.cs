namespace Games.Domain.GastroChallenges;

/// <summary>How many times an entry was chosen over one opponent, and how many times the opponent was.</summary>
public sealed record DuelResult(Guid OpponentEntryId, int Wins, int Losses);
