using Games.Application.ChallengeSearching;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Search;

namespace Games.Infrastructure.Persistence.ChallengeSearching;

internal sealed class ChallengeSearchReadRepository : IChallengeSearchReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ChallengeSearchReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Social challenges are not searched: a player has no page to open them on (only administrators manage them).
    public async Task<ChallengeSearchResultDto> SearchPublishedAsync(string text, int limit)
    {
        var query = SearchText.Normalize(text.Trim());
        var quizzes = _dbContext.Quizzes
            .Where(quiz => quiz.Status == QuizStatus.Published)
            .Select(quiz => new SearchCandidate
            {
                Id = quiz.Id,
                Type = nameof(Quiz),
                Title = quiz.Name,
                Description = quiz.Instructions,
                TitleSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(quiz.Name)),
                SecondarySimilarity = 0,
                DescriptionSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(quiz.Instructions))
            });
        var locationChallenges = _dbContext.LocationChallenges
            .Where(challenge => challenge.Status == LocationChallengeStatus.Published)
            .Select(challenge => new SearchCandidate
            {
                Id = challenge.Id,
                Type = nameof(LocationChallenge),
                Title = challenge.Name,
                Description = null,
                TitleSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(challenge.Name)),
                SecondarySimilarity = 0,
                DescriptionSimilarity = 0
            });
        var candidates = await quizzes
            .Concat(locationChallenges)
            .Where(SearchRanking.IsCandidate)
            .ToListAsync();

        var outcome = SearchRanking.Rank(text, candidates);
        var hits = outcome.Hits
            .Take(limit)
            .Select(hit => new ChallengeSearchHitDto(hit.Id, hit.Type, hit.Title, hit.Description))
            .ToList();
        return new ChallengeSearchResultDto(hits, outcome.Hits.Count, outcome.SuggestedWord, outcome.SuggestionSimilarity);
    }
}
