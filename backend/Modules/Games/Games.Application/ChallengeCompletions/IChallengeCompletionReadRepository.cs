namespace Games.Application.ChallengeCompletions;

public interface IChallengeCompletionReadRepository
{
    Task<int> GetTotalExperiencePointsAsync(Guid playerId);
}
