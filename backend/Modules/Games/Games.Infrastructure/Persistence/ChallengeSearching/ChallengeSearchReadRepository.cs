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
        var candidates = await QuizCandidates(query)
            .Concat(LocationChallengeCandidates(query))
            .Where(SearchRanking.IsCandidate)
            .ToListAsync();

        return ToSearchResult(SearchRanking.Rank(text, candidates), limit);
    }

    private IQueryable<SearchCandidate> QuizCandidates(string query)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.QuestId == null && quiz.Status == QuizStatus.Published)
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
    }

    private IQueryable<SearchCandidate> LocationChallengeCandidates(string query)
    {
        return _dbContext.LocationChallenges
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
    }

    private static ChallengeSearchResultDto ToSearchResult(SearchOutcome outcome, int limit)
    {
        var hits = outcome.Hits
            .Take(limit)
            .Select(hit => new ChallengeSearchHitDto(hit.Id, hit.Type, hit.Title, hit.Description))
            .ToList();
        return new ChallengeSearchResultDto(hits, outcome.Hits.Count, outcome.SuggestedWord, outcome.SuggestionSimilarity);
    }
}
