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
        var time = TimeOnly.FromDateTime(now);
        var challenges = _dbContext.SocialChallenges
            .Where(challenge => challenge.Status == SocialChallengeStatus.Published
                && challenge.ActiveFrom <= time && time < challenge.ActiveUntil
                && !_dbContext.ChallengeCompletions.Any(completion =>
                    completion.ChallengeId == challenge.Id && completion.PlayerId == playerId))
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

    public async Task<SocialChallengeParticipationDto> GetParticipationAsync(
        Guid playerId, Guid challengeId, DateTime now)
    {
        var time = TimeOnly.FromDateTime(now);
        var today = now.Date;
        var cutoff = SocialChallengeExecution.PresenceCutoff(now);
        var completions = _dbContext.ChallengeCompletions.Where(completion =>
            completion.ChallengeId == challengeId && completion.PlayerId == playerId
            && completion.ChallengeType == ChallengeType.Social);

        var executions = _dbContext.SocialChallengeExecutions.Where(execution =>
            execution.ChallengeId == challengeId && execution.Status == SocialChallengeExecutionStatus.Active
            && execution.StartedAt >= today
            && execution.Participants.Any(participant => participant.PlayerId == playerId));

        var participation = await (
            from challenge in _dbContext.SocialChallenges
            where challenge.Id == challengeId
            from completion in completions.DefaultIfEmpty()
            from execution in executions.DefaultIfEmpty()
            let isAvailable = challenge.Status == SocialChallengeStatus.Published
                && challenge.ActiveFrom <= time && time < challenge.ActiveUntil
            let isParticipating = isAvailable && completion == null && execution != null
            select new SocialChallengeParticipationDto(
                challenge.Id, challenge.Name, challenge.ActiveFrom, challenge.ActiveUntil,
                challenge.RequiredParticipants, challenge.RadiusMeters, challenge.ExperiencePoints,
                completion != null ? SocialChallengeParticipationStatus.Completed
                    : isParticipating ? SocialChallengeParticipationStatus.Participating
                    : isAvailable ? SocialChallengeParticipationStatus.Available
                    : SocialChallengeParticipationStatus.Unavailable,
                isParticipating ? execution!.Id : null,
                isParticipating ? execution!.Participants.Count(participant =>
                    participant.PresenceConfirmedAt > cutoff) : 0,
                isParticipating && execution!.Participants.Any(participant =>
                    participant.PlayerId == playerId && participant.PresenceConfirmedAt > cutoff),
                completion != null ? challenge.CompletionMessage : null,
                completion != null ? completion.CompletedAt : null,
                completion != null ? completion.ExperiencePointsAwarded : null,
                isAvailable && completion == null ? challenge.Latitude : null,
                isAvailable && completion == null ? challenge.Longitude : null))
            .FirstOrDefaultAsync();

        if (participation is not null)
        {
            return participation;
        }

        // The personal result survives an administrator deleting the archived challenge.
        var savedCompletion = await completions.FirstOrDefaultAsync();
        return new SocialChallengeParticipationDto(challengeId, null, null, null, null, null, null,
            savedCompletion is null ? SocialChallengeParticipationStatus.Unavailable : SocialChallengeParticipationStatus.Completed,
            null, 0, false, null, savedCompletion?.CompletedAt, savedCompletion?.ExperiencePointsAwarded,
            null, null);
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
