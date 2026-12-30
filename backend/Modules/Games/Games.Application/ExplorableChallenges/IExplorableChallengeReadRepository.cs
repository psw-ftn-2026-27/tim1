namespace Games.Application.ExplorableChallenges;

public interface IExplorableChallengeReadRepository
{
    /// <summary>
    /// Published challenges that have a location: quizzes with a location (not those of a quest),
    /// location challenges at their start, and social challenges.
    /// </summary>
    Task<IReadOnlyList<ExplorableChallengeDto>> GetPublishedAsync();
}
