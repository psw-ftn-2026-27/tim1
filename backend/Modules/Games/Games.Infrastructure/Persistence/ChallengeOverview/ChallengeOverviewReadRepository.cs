using Games.Application.ChallengeOverview;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Infrastructure.Search;

namespace Games.Infrastructure.Persistence.ChallengeOverview;

internal sealed class ChallengeOverviewReadRepository : IChallengeOverviewReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ChallengeOverviewReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ChallengeOverviewDto> GetAllAsync(string? name, string? type, string? status, int page, int pageSize)
    {
        // Without a name the similarity is 0 and unused: the list stays ordered by name.
        var query = SearchText.Normalize(name?.Trim() ?? "");
        var quizzes = _dbContext.Quizzes.Select(quiz => new
        {
            quiz.Id,
            quiz.Name,
            Type = nameof(Quiz),
            Status = quiz.Status.ToString(),
            CreatedAt = (DateTime?)quiz.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(quiz.Name))
        });
        var socialChallenges = _dbContext.SocialChallenges.Select(challenge => new
        {
            challenge.Id,
            challenge.Name,
            Type = nameof(SocialChallenge),
            Status = challenge.Status.ToString(),
            challenge.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(challenge.Name))
        });
        var locationChallenges = _dbContext.LocationChallenges.Select(challenge => new
        {
            challenge.Id,
            challenge.Name,
            Type = nameof(LocationChallenge),
            Status = challenge.Status.ToString(),
            CreatedAt = (DateTime?)challenge.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(challenge.Name))
        });

        var challenges = quizzes.Concat(socialChallenges).Concat(locationChallenges);
        var hasChallenges = await challenges.AnyAsync();

        var searching = query.Length > 0;
        if (searching)
        {
            challenges = challenges.Where(challenge => challenge.Similarity >= SearchRanking.MatchThreshold);
        }

        if (type is not null)
        {
            challenges = challenges.Where(challenge => challenge.Type == type);
        }

        if (status is not null)
        {
            challenges = challenges.Where(challenge => challenge.Status == status);
        }

        var totalCount = await challenges.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        var ordered = searching
            ? challenges.OrderByDescending(challenge => challenge.Similarity).ThenBy(challenge => challenge.Name)
            : challenges.OrderBy(challenge => challenge.Name);
        var items = offset >= totalCount
            ? []
            : await ordered
                .ThenBy(challenge => challenge.Type)
                .ThenBy(challenge => challenge.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(challenge => new ChallengeOverviewItemDto(
                    challenge.Id, challenge.Name, challenge.Type, challenge.Status, challenge.CreatedAt))
                .ToListAsync();

        return new ChallengeOverviewDto(new PageResult<ChallengeOverviewItemDto>(items, totalCount), hasChallenges);
    }
}
