using Games.Application.SocialChallengeManagement;
using Games.Application.SocialChallengeParticipation;
using Games.Application.SocialChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.SocialChallenges;

internal sealed class SocialChallengeReadRepository : ISocialChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<SocialChallengeDto?> GetByIdAsync(Guid id)
    {
        return ProjectToDtos(_dbContext.SocialChallenges.Where(challenge => challenge.Id == id)).FirstOrDefaultAsync();
    }

    public async Task<PageResult<SocialChallengeDto>> GetAllAsync(int page, int pageSize)
    {
        // Names are not unique, so the ID breaks ties and keeps every page stable.
        var challenges = _dbContext.SocialChallenges
            .OrderBy(challenge => challenge.Name)
            .ThenBy(challenge => challenge.Id);

        var totalCount = await challenges.CountAsync();
        var items = await ProjectToDtos(challenges)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<SocialChallengeDto>(items, totalCount);
    }

    public async Task<PageResult<AvailableSocialChallengeDto>> GetAvailableAsync(
        Guid playerId, DateTime now, int page, int pageSize)
    {
        var completions = SocialCompletionsFor(playerId);
        var challenges = AvailableChallengesAt(now)
            .Where(challenge => !completions.Any(completion => completion.ChallengeId == challenge.Id))
            .OrderBy(challenge => challenge.Name)
            .ThenBy(challenge => challenge.Id);

        var totalCount = await challenges.CountAsync();
        var items = await challenges
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(challenge => new AvailableSocialChallengeDto(challenge.Id, challenge.Name,
                challenge.ActiveFrom, challenge.ActiveUntil, challenge.RequiredParticipants, challenge.ExperiencePoints))
            .ToListAsync();

        return new PageResult<AvailableSocialChallengeDto>(items, totalCount);
    }

    public async Task<SocialChallengeParticipationData> GetParticipationAsync(
        Guid playerId, Guid challengeId, DateTime now)
    {
        var completions = SocialCompletionsFor(playerId).Where(completion => completion.ChallengeId == challengeId);
        var available = AvailableChallengesAt(now);
        var executions = CurrentExecutionsFor(playerId, challengeId, now.Date);
        var cutoff = SocialChallengeExecution.PresenceCutoff(now);

        var participation = await (
            from challenge in _dbContext.SocialChallenges
            where challenge.Id == challengeId
            from completion in completions.DefaultIfEmpty()
            from execution in executions.DefaultIfEmpty()
            select new SocialChallengeParticipationData(
                new SocialChallengeDto(challenge.Id, challenge.Name, challenge.ActiveFrom, challenge.ActiveUntil,
                    challenge.RequiredParticipants, challenge.RadiusMeters, challenge.ExperiencePoints,
                    challenge.CompletionMessage, challenge.Latitude, challenge.Longitude, challenge.Status),
                available.Any(candidate => candidate.Id == challenge.Id),
                execution == null ? null : new SocialChallengeAttendance(
                    execution.Id,
                    execution.Participants.Count(participant => participant.PresenceConfirmedAt > cutoff),
                    execution.Participants.Any(participant =>
                        participant.PlayerId == playerId && participant.PresenceConfirmedAt > cutoff)),
                completion == null ? null : new SocialChallengeResult(
                    completion.CompletedAt, completion.ExperiencePointsAwarded)))
            .FirstOrDefaultAsync();

        if (participation is not null)
        {
            return participation;
        }

        // The personal result survives an administrator deleting the archived challenge.
        var savedResult = await completions.Select(completion => new SocialChallengeResult(
            completion.CompletedAt, completion.ExperiencePointsAwarded)).FirstOrDefaultAsync();
        return new SocialChallengeParticipationData(null, false, null, savedResult);
    }

    private IQueryable<SocialChallengeExecution> CurrentExecutionsFor(Guid playerId, Guid challengeId, DateTime today) =>
        _dbContext.SocialChallengeExecutions.Where(execution => execution.ChallengeId == challengeId
            && execution.Status == SocialChallengeExecutionStatus.Active
            && execution.StartedAt >= today
            && execution.Participants.Any(participant => participant.PlayerId == playerId));

    private IQueryable<ChallengeCompletion> SocialCompletionsFor(Guid playerId) =>
        _dbContext.ChallengeCompletions.Where(completion =>
            completion.PlayerId == playerId && completion.ChallengeType == ChallengeType.Social);

    private IQueryable<SocialChallenge> AvailableChallengesAt(DateTime now)
    {
        var time = TimeOnly.FromDateTime(now);
        return _dbContext.SocialChallenges.Where(challenge => challenge.Status == SocialChallengeStatus.Published
            && challenge.ActiveFrom <= time && time < challenge.ActiveUntil);
    }

    private static IQueryable<SocialChallengeDto> ProjectToDtos(IQueryable<SocialChallenge> challenges)
    {
        return challenges.Select(challenge => new SocialChallengeDto(
            challenge.Id,
            challenge.Name,
            challenge.ActiveFrom,
            challenge.ActiveUntil,
            challenge.RequiredParticipants,
            challenge.RadiusMeters,
            challenge.ExperiencePoints,
            challenge.CompletionMessage,
            challenge.Latitude,
            challenge.Longitude,
            challenge.Status));
    }
}
