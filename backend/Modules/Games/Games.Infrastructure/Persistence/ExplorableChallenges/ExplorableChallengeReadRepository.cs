using Games.Application.ExplorableChallenges;
using Games.Application.LocationChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorableChallenges;

internal sealed class ExplorableChallengeReadRepository : IExplorableChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorableChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Three small queries, one per kind of challenge; a quiz of a quest belongs to its quest.
    public async Task<IReadOnlyList<ExplorableChallengeDto>> GetPublishedAsync()
    {
        var quizzes = await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.Status == QuizStatus.Published && quiz.QuestId == null
                && quiz.Latitude != null && quiz.Longitude != null)
            .Select(quiz => new ExplorableChallengeDto(
                quiz.Id, quiz.Name, ChallengeType.Quiz, new LocationDto(quiz.Latitude!.Value, quiz.Longitude!.Value)))
            .ToListAsync();

        var locationChallenges = await _dbContext.LocationChallenges
            .AsNoTracking()
            .Where(challenge => challenge.Status == LocationChallengeStatus.Published)
            .Select(challenge => new ExplorableChallengeDto(
                challenge.Id,
                challenge.Name,
                ChallengeType.Location,
                new LocationDto(challenge.StartLocation.Latitude, challenge.StartLocation.Longitude)))
            .ToListAsync();

        var socialChallenges = await _dbContext.SocialChallenges
            .AsNoTracking()
            .Where(challenge => challenge.Status == SocialChallengeStatus.Published)
            .Select(challenge => new ExplorableChallengeDto(
                challenge.Id, challenge.Name, ChallengeType.Social, new LocationDto(challenge.Latitude, challenge.Longitude)))
            .ToListAsync();

        return [.. quizzes, .. locationChallenges, .. socialChallenges];
    }
}
