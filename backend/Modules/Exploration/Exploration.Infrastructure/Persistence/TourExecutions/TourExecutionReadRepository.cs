using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Application.TourStatistics;
using Exploration.Application.Tours;
using Exploration.Contracts;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionReadRepository : ITourExecutionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<CompletedTourSessionDto?> GetCompletedTourSessionAsync(Guid userId, Guid sessionId)
    {
        var completedSessions = CompletedSessions(userId);

        var query =
            from session in completedSessions
            where session.Id == sessionId
            join tour in _dbContext.Tours on session.TourId equals tour.Id
            from firstSession in completedSessions
                .Where(candidate => candidate.TourId == session.TourId)
                .OrderBy(candidate => candidate.EndedAt)
                .ThenBy(candidate => candidate.Id)
                .Take(1)
            select new CompletedTourSessionDto(
                session.Id,
                session.TourId,
                tour.Name,
                session.EndedAt!.Value,
                firstSession.Id,
                firstSession.RequiredKeypointCountAtCompletion);

        return query.SingleOrDefaultAsync();
    }

    public async Task<PageResult<CompletedTourExecutionDto>> GetCompletedSessionsAsync(Guid touristId, int page, int pageSize)
    {
        var history = from session in CompletedSessions(touristId)
                      join tour in _dbContext.Tours on session.TourId equals tour.Id
                      select new { session.Id, TourName = tour.Name, CompletedAt = session.EndedAt!.Value };
        var totalCount = await history.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        if (skip >= totalCount)
        {
            return new PageResult<CompletedTourExecutionDto>([], totalCount);
        }

        var items = await history.OrderByDescending(session => session.CompletedAt)
            .ThenByDescending(session => session.Id)
            .Skip((int)skip).Take(pageSize)
            .Select(session => new CompletedTourExecutionDto(session.Id, session.TourName, session.CompletedAt))
            .ToListAsync();
        return new PageResult<CompletedTourExecutionDto>(items, totalCount);
    }

    private IQueryable<TourExecution> CompletedSessions(Guid touristId)
        => _dbContext.TourExecutions.Where(session => session.TouristId == touristId
            && session.Status == TourExecutionStatus.Completed && session.EndedAt != null);

    public Task<List<PurchasedTourDto>> GetPurchasedToursAsync(Guid touristId, List<Guid> tourIds)
    {
        return _dbContext.Tours
            .Where(tour => tourIds.Contains(tour.Id))
            .OrderBy(tour => tour.Name)
            .Select(tour => new PurchasedTourDto(
                tour.Id,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                _dbContext.TourExecutions
                    .Where(execution => execution.TouristId == touristId
                        && execution.TourId == tour.Id
                        && execution.Status == TourExecutionStatus.Active)
                    .Select(execution => (Guid?)execution.Id)
                    .FirstOrDefault()))
            .ToListAsync();
    }

    public Task<List<TouristExecutionDto>> GetByTouristAsync(Guid touristId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId)
            .OrderBy(execution => execution.StartedAt)
            .Select(execution => new TouristExecutionDto(
                execution.TourId,
                execution.Status == TourExecutionStatus.Completed ? execution.EndedAt : null,
                execution.ReachedKeypoints
                    .Select(reached => new ReachedKeypointDto(reached.KeypointId, reached.ReachedAt))
                    .ToList()))
            .ToListAsync();
    }

    // Published and archived tours both count, because both have had sessions (P1, P7).
    public async Task<TourStatisticsOverviewDto> GetAuthorOverviewAsync(Guid authorId)
    {
        var tours = await _dbContext.Tours
            .Where(tour => tour.AuthorId == authorId && tour.Status != TourStatus.Draft)
            .OrderBy(tour => tour.Name)
            .Select(tour => new StatisticsTourDto(tour.Id, tour.Name, tour.Status))
            .ToListAsync();
        var tourIds = tours.Select(tour => tour.Id).ToList();

        var sessions = _dbContext.TourExecutions.Where(execution => tourIds.Contains(execution.TourId));
        var sessionCount = await sessions.CountAsync();
        var completedCount = await sessions.CountAsync(execution => execution.Status == TourExecutionStatus.Completed);

        return new TourStatisticsOverviewDto(sessionCount, Percentage(completedCount, sessionCount), tours);
    }

    // The tour and its sessions are read in SQL; the averages over the reached keypoints
    // (stored as jsonb) are computed in memory from those rows.
    public async Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid authorId, Guid tourId)
    {
        var tour = await _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId && tour.Status != TourStatus.Draft)
            .Select(tour => new TourRow(
                tour.Id,
                tour.Name,
                tour.Keypoints
                    .Select(keypoint => new KeypointRow(
                        keypoint.Id,
                        keypoint.Name,
                        new CoordinateDto(keypoint.Location.Latitude, keypoint.Location.Longitude)))
                    .ToList()))
            .FirstOrDefaultAsync();
        if (tour is null)
        {
            return null;
        }

        var sessions = await _dbContext.TourExecutions
            .Where(execution => execution.TourId == tourId)
            .Select(execution => new SessionRow(
                execution.Status,
                execution.StartedAt,
                execution.EndedAt,
                execution.ReachedKeypoints
                    .Select(reached => new ReachedRow(reached.KeypointId, reached.ReachedAt))
                    .ToList()))
            .ToListAsync();

        var completed = sessions.Where(session => session.Status == TourExecutionStatus.Completed).ToList();
        var abandoned = sessions.Where(session => session.Status == TourExecutionStatus.Abandoned).ToList();

        // P3: only completed sessions, from start to end.
        var averageDuration = AverageOrNull(completed
            .Select(session => (session.EndedAt!.Value - session.StartedAt).TotalSeconds));

        var keypoints = new List<KeypointStatisticsDto>();
        for (var index = 0; index < tour.Keypoints.Count; index++)
        {
            var keypoint = tour.Keypoints[index];
            Guid? previousId = index == 0 ? null : tour.Keypoints[index - 1].Id;
            var reachedCount = sessions.Count(session => ReachedAt(session, keypoint.Id) is not null);

            keypoints.Add(new KeypointStatisticsDto(
                keypoint.Id,
                keypoint.Name,
                keypoint.Location,
                reachedCount,
                Percentage(reachedCount, sessions.Count),
                AverageOrNull(sessions
                    .Select(session => SecondsFromPrevious(session, previousId, keypoint.Id))
                    .OfType<double>())));
        }

        return new TourStatisticsDto(
            tour.Id,
            tour.Name,
            sessions.Count,
            completed.Count,
            abandoned.Count,
            averageDuration,
            DropOffKeypointId(abandoned, tour.Keypoints),
            keypoints);
    }

    // P5: only sessions that reached both keypoints; the first keypoint is measured from the start.
    private static double? SecondsFromPrevious(SessionRow session, Guid? previousId, Guid keypointId)
    {
        var reachedAt = ReachedAt(session, keypointId);
        if (reachedAt is null)
        {
            return null;
        }
        if (previousId is null)
        {
            return (reachedAt.Value - session.StartedAt).TotalSeconds;
        }

        var previousReachedAt = ReachedAt(session, previousId.Value);
        if (previousReachedAt is null)
        {
            return null;
        }
        return (reachedAt.Value - previousReachedAt.Value).TotalSeconds;
    }

    // P6: the keypoint most often reached last in abandoned sessions. Keypoints reached at the
    // same moment count the later one in the tour as last; a tie in frequency goes to the
    // keypoint earlier in the tour.
    private static Guid? DropOffKeypointId(List<SessionRow> abandoned, List<KeypointRow> keypoints)
    {
        var order = keypoints.Select(keypoint => keypoint.Id).ToList();

        return abandoned
            .Select(session => session.ReachedKeypoints
                .Where(reached => order.Contains(reached.KeypointId))
                .OrderBy(reached => reached.ReachedAt)
                .ThenBy(reached => order.IndexOf(reached.KeypointId))
                .Select(reached => (Guid?)reached.KeypointId)
                .LastOrDefault())
            .OfType<Guid>()
            .GroupBy(keypointId => keypointId)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => order.IndexOf(group.Key))
            .Select(group => (Guid?)group.Key)
            .FirstOrDefault();
    }

    private static DateTime? ReachedAt(SessionRow session, Guid keypointId)
    {
        return session.ReachedKeypoints
            .Where(reached => reached.KeypointId == keypointId)
            .Select(reached => (DateTime?)reached.ReachedAt)
            .FirstOrDefault();
    }

    // P8: no values means no average, not zero.
    private static double? AverageOrNull(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : list.Average();
    }

    private static double Percentage(int part, int whole)
    {
        return whole == 0 ? 0 : part * 100.0 / whole;
    }

    private sealed record TourRow(Guid Id, string Name, List<KeypointRow> Keypoints);

    private sealed record KeypointRow(Guid Id, string Name, CoordinateDto Location);

    private sealed record SessionRow(
        TourExecutionStatus Status,
        DateTime StartedAt,
        DateTime? EndedAt,
        List<ReachedRow> ReachedKeypoints);

    private sealed record ReachedRow(Guid KeypointId, DateTime ReachedAt);
}
