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
        var challenges = QuizRows(query)
            .Concat(SocialChallengeRows(query))
            .Concat(LocationChallengeRows(query));
        var hasChallenges = await challenges.AnyAsync();

        var searching = query.Length > 0;
        var filtered = Filter(challenges, searching, type, status);
        var totalCount = await filtered.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        var ordered = searching
            ? filtered.OrderByDescending(challenge => challenge.Similarity).ThenBy(challenge => challenge.Name)
            : filtered.OrderBy(challenge => challenge.Name);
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

    private IQueryable<ChallengeRow> QuizRows(string query)
    {
        return _dbContext.Quizzes.Where(quiz => quiz.QuestId == null).Select(quiz => new ChallengeRow
        {
            Id = quiz.Id,
            Name = quiz.Name,
            Type = nameof(Quiz),
            Status = quiz.Status.ToString(),
            CreatedAt = quiz.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(quiz.Name))
        });
    }

    private IQueryable<ChallengeRow> SocialChallengeRows(string query)
    {
        return _dbContext.SocialChallenges.Select(challenge => new ChallengeRow
        {
            Id = challenge.Id,
            Name = challenge.Name,
            Type = nameof(SocialChallenge),
            Status = challenge.Status.ToString(),
            CreatedAt = challenge.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(challenge.Name))
        });
    }

    private IQueryable<ChallengeRow> LocationChallengeRows(string query)
    {
        return _dbContext.LocationChallenges.Select(challenge => new ChallengeRow
        {
            Id = challenge.Id,
            Name = challenge.Name,
            Type = nameof(LocationChallenge),
            Status = challenge.Status.ToString(),
            CreatedAt = challenge.CreatedAt,
            Similarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(challenge.Name))
        });
    }

    private static IQueryable<ChallengeRow> Filter(
        IQueryable<ChallengeRow> challenges, bool searching, string? type, string? status)
    {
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

        return challenges;
    }

    // The three kinds of challenge shaped alike, so one query can union them. A class with init
    // properties rather than a record, like SearchCandidate, so a LINQ query can still filter on it.
    private sealed class ChallengeRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Type { get; init; } = "";
        public string Status { get; init; } = "";
        public DateTime? CreatedAt { get; init; }
        public double Similarity { get; init; }
    }
}
