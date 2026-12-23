namespace Games.Application.ChallengeSearching;

/// <summary>Searches all three kinds of challenge at once, like the challenge overview lists them at once.</summary>
public interface IChallengeSearchReadRepository
{
    Task<ChallengeSearchResultDto> SearchPublishedAsync(string text, int limit);
}
