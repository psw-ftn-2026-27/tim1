namespace Games.Application.ChallengeCompletions;

public interface IChallengeCompletionReadRepository
{
    Task<int> GetTotalExperiencePointsAsync(Guid playerId);
    Task<List<PlayerCompletionDto>> GetByPlayerAsync(Guid playerId);
}
